using System.Text.Json;
using FluentValidation;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.ConcludeExamCase;

public sealed record ConcludeExamCaseCommand(
    Guid ExamCaseId,
    short? FinalClassification,
    string? OverrideReason,
    string? CurrentDiseasesSummary,
    string? Recommendations,
    string? StructuredConclusionJson,
    DateOnly? ValidUntilDate,
    int RowVersion,
    Guid? PractitionerId = null,
    Guid? ApprovedByPractitionerId = null) : IRequest<Result<ConclusionVersionDto>>;

internal sealed class ConcludeExamCaseCommandValidator : AbstractValidator<ConcludeExamCaseCommand>
{
    public ConcludeExamCaseCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .WithMessage("rowVersion phải lớn hơn 0.");

        RuleFor(x => x.FinalClassification)
            .InclusiveBetween((short)1, (short)5)
            .When(x => x.FinalClassification.HasValue)
            .WithMessage("Phân loại sức khỏe cuối cùng phải từ Loại I (1) đến Loại V (5).");

        RuleFor(x => x.StructuredConclusionJson)
            .Must(BeValidJsonObjectOrNull)
            .WithMessage("structuredConclusionJson phải là một đối tượng JSON hợp lệ.");
    }

    private static bool BeValidJsonObjectOrNull(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

internal sealed class ConcludeExamCaseCommandHandler(
    IConclusionRepository conclusionRepository,
    ICaseReadinessEvaluator readinessEvaluator,
    IHealthClassificationRuleEngine ruleEngine,
    IPractitionerAuthorizer practitionerAuthorizer,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<ConcludeExamCaseCommand, Result<ConclusionVersionDto>>
{
    public async Task<Result<ConclusionVersionDto>> Handle(
        ConcludeExamCaseCommand request,
        CancellationToken cancellationToken)
    {
        var authResult = await ConclusionAuthorizationHelper.AuthorizeConcludingPractitionerAsync(
            currentUser,
            practitionerAuthorizer,
            request.PractitionerId,
            cancellationToken);

        if (authResult.IsFailure)
        {
            return authResult.Error;
        }

        var concludingDoctor = authResult.Value;

        AuthorizedPractitionerDto? approver = null;
        if (request.ApprovedByPractitionerId.HasValue)
        {
            var approverResult = await practitionerAuthorizer.AuthorizePractitionerByIdAsync(
                request.ApprovedByPractitionerId.Value,
                cancellationToken);

            if (approverResult.IsFailure)
            {
                return approverResult.Error;
            }

            if (!approverResult.Value.CanConcludeKsk)
            {
                return Error.Forbidden(
                    "Iam.CannotConcludeKsk",
                    $"Người phê duyệt ({approverResult.Value.FullName}) không có thẩm quyền ký kết luận KSK.");
            }

            approver = approverResult.Value;
        }

        var examCase = await conclusionRepository.GetCaseForConclusionAsync(request.ExamCaseId, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        if (examCase.RowVersion != request.RowVersion)
        {
            return Error.Conflict(
                "ExamCase.ConcurrencyConflict",
                "Hồ sơ khám đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        if (examCase.Status is not (ExamCaseStatuses.ReadyForConclusion or ExamCaseStatuses.Amended))
        {
            return Error.Unprocessable(
                "ExamCase.InvalidStatusForConclusion",
                $"Chỉ cho phép ký kết luận khi hồ sơ ở trạng thái READY_FOR_CONCLUSION hoặc AMENDED (hiện tại: '{examCase.Status}').");
        }

        var readiness = await readinessEvaluator.EvaluateAsync(examCase, cancellationToken);
        if (!readiness.IsReady)
        {
            return Error.Unprocessable(
                "ExamCase.NotReadyForConclusion",
                $"Hồ sơ '{examCase.CaseCode}' chưa đủ điều kiện kết luận: {string.Join("; ", readiness.MissingSummary)}");
        }

        var specialtyIds = examCase.Stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);
        var paramDefs = await conclusionRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            examCase.Patient.Gender,
            cancellationToken);
        var diagnosticOrders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);

        var evaluation = ruleEngine.Evaluate(new HealthClassificationContext(
            examCase,
            specialties,
            paramDefs.ToDictionary(p => p.Id),
            diagnosticOrders));

        var trimmedOverride = NormalizeText(request.OverrideReason);
        var trimmedDiseases = NormalizeText(request.CurrentDiseasesSummary);
        var trimmedRecommendations = NormalizeText(request.Recommendations);
        var trimmedStructured = NormalizeText(request.StructuredConclusionJson);

        if (!evaluation.IsClassificationApplicable)
        {
            if (request.FinalClassification.HasValue)
            {
                return Error.Unprocessable(
                    "Conclusion.ClassificationNotApplicable",
                    "Hồ sơ khám theo yêu cầu (ON_DEMAND) không áp dụng phân loại sức khỏe tổng quát Loại I–V.");
            }
        }
        else
        {
            if (!request.FinalClassification.HasValue)
            {
                return Error.Unprocessable(
                    "Conclusion.FinalClassificationRequired",
                    "Bắt buộc chọn phân loại sức khỏe cuối cùng (Loại I–V) trước khi khóa hồ sơ.");
            }

            if (evaluation.SuggestedClassification.HasValue &&
                request.FinalClassification.Value != evaluation.SuggestedClassification.Value &&
                (trimmedOverride is null || trimmedOverride.Length < 10))
            {
                return Error.Validation(
                    "Conclusion.OverrideReasonRequired",
                    $"Khi bác sĩ chọn phân loại khác gợi ý hệ thống (gợi ý: Loại {evaluation.SuggestedClassification.Value}), bắt buộc nhập lý do điều chỉnh tối thiểu 10 ký tự.");
            }
        }

        var isAmendment = examCase.Status == ExamCaseStatuses.Amended;
        var previousCurrent = examCase.ConclusionVersions.FirstOrDefault(v => v.IsCurrent)
            ?? examCase.ConclusionVersions.OrderByDescending(v => v.VersionNo).FirstOrDefault();

        if (isAmendment)
        {
            if (previousCurrent is null)
            {
                return Error.Unprocessable(
                    "Conclusion.MissingPreviousVersion",
                    "Không tìm thấy phiên bản kết luận trước đó để đính chính.");
            }

            if (string.IsNullOrWhiteSpace(examCase.PendingAmendmentReason) ||
                examCase.PendingAmendmentReason.Trim().Length < 10)
            {
                return Error.Unprocessable(
                    "Conclusion.AmendmentReasonMissing",
                    "Hồ sơ đính chính thiếu lý do mở đính chính hợp lệ (>= 10 ký tự).");
            }

            var hasConclusionDiff =
                previousCurrent.FinalClassification != request.FinalClassification ||
                !string.Equals(NormalizeText(previousCurrent.CurrentDiseasesSummary), trimmedDiseases, StringComparison.Ordinal) ||
                !string.Equals(NormalizeText(previousCurrent.Recommendations), trimmedRecommendations, StringComparison.Ordinal) ||
                !string.Equals(NormalizeText(previousCurrent.StructuredConclusionJson), trimmedStructured, StringComparison.Ordinal) ||
                !string.Equals(NormalizeText(previousCurrent.OverrideReason), trimmedOverride, StringComparison.Ordinal);

            if (!examCase.AmendmentHasChanges && !hasConclusionDiff)
            {
                return Error.Unprocessable(
                    "Conclusion.NoAmendmentChanges",
                    "Chưa có thay đổi thực tế nào so với phiên bản kết luận trước đó để phát hành bản đính chính mới.");
            }
        }

        var now = clock.UtcNow;
        var ruleSnapshotJson = ruleEngine.SerializeSnapshot(evaluation);
        var defaultValidUntil = examCase.PurposeType is ExamPurposeTypes.StudyOrWork or ExamPurposeTypes.Periodic
            ? clock.Today.AddYears(1)
            : (DateOnly?)null;
        var validUntilDate = request.ValidUntilDate ?? examCase.ValidUntilDate ?? defaultValidUntil;

        var refreshedPatientSnapshot = !isAmendment
            ? JsonSerializer.Serialize(PatientSnapshotDto.FromPatient(examCase.Patient), KskJsonOptions.CamelCase)
            : null;

        var beforeStatus = examCase.Status;
        var beforeVersionNo = previousCurrent?.VersionNo;
        var beforeClassification = previousCurrent?.FinalClassification;

        var newVersion = new ConclusionVersion
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            VersionNo = (short)((previousCurrent?.VersionNo ?? 0) + 1),
            IsCurrent = true,
            SupersedesId = isAmendment ? previousCurrent?.Id : null,
            SuggestedClassification = evaluation.SuggestedClassification,
            FinalClassification = request.FinalClassification,
            OverrideReason = trimmedOverride,
            CurrentDiseasesSummary = trimmedDiseases,
            Recommendations = trimmedRecommendations,
            StructuredConclusionJson = trimmedStructured,
            AmendmentReason = isAmendment ? examCase.PendingAmendmentReason!.Trim() : null,
            RuleEvaluationSnapshotJson = ruleSnapshotJson,
            ConcludedBy = concludingDoctor.PractitionerId,
            ApprovedBy = approver?.PractitionerId ?? concludingDoctor.PractitionerId,
            ConcludedAt = now
        };

        Error? domainError = null;

        await conclusionRepository.ExecuteInTransactionAsync(async ct =>
        {
            var lockResult = examCase.LockWithConclusion(
                refreshedPatientSnapshot,
                now,
                validUntilDate,
                request.RowVersion);

            if (lockResult.IsFailure)
            {
                domainError = lockResult.Error;
                return;
            }

            await conclusionRepository.SupersedeAndInsertConclusionAsync(
                isAmendment ? previousCurrent : null,
                newVersion,
                ct);

            await auditLogWriter.WriteAsync(
                new AuditLogEntry(
                    Action: isAmendment ? "CONCLUDE_AMENDMENT" : "CONCLUDE_CASE",
                    EntitySchema: "ksk",
                    EntityName: "exam_cases",
                    EntityId: examCase.Id,
                    Reason: isAmendment
                        ? newVersion.AmendmentReason
                        : trimmedOverride ?? $"Chốt kết luận sức khỏe phiên bản v{newVersion.VersionNo}",
                    BeforeSnapshot: JsonSerializer.Serialize(new
                    {
                        status = beforeStatus,
                        previousVersionNo = beforeVersionNo,
                        previousFinalClassification = beforeClassification
                    }, KskJsonOptions.CamelCase),
                    AfterSnapshot: JsonSerializer.Serialize(new
                    {
                        status = examCase.Status,
                        versionId = newVersion.Id,
                        versionNo = newVersion.VersionNo,
                        supersedesId = newVersion.SupersedesId,
                        suggestedClassification = newVersion.SuggestedClassification,
                        finalClassification = newVersion.FinalClassification,
                        overrideReason = newVersion.OverrideReason,
                        concludedBy = newVersion.ConcludedBy
                    }, KskJsonOptions.CamelCase)),
                ct);
        }, cancellationToken);

        if (domainError is not null)
        {
            return domainError;
        }

        var pracMap = new Dictionary<Guid, PractitionerLookupDto>
        {
            [concludingDoctor.PractitionerId] = new(
                concludingDoctor.PractitionerId,
                concludingDoctor.PractitionerCode,
                concludingDoctor.FullName,
                concludingDoctor.ProfessionalTitle,
                concludingDoctor.LicenseNumber)
        };
        if (approver is not null && approver.PractitionerId != concludingDoctor.PractitionerId)
        {
            pracMap[approver.PractitionerId] = new(
                approver.PractitionerId,
                approver.PractitionerCode,
                approver.FullName,
                approver.ProfessionalTitle,
                approver.LicenseNumber);
        }

        return ConclusionMapper.ToDto(newVersion, pracMap);
    }

    private static string? NormalizeText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
