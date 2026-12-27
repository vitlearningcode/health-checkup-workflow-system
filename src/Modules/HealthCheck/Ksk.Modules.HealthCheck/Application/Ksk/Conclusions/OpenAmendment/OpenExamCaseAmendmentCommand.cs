using System.Text.Json;
using FluentValidation;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.OpenAmendment;

public sealed record OpenExamCaseAmendmentResultDto(
    Guid ExamCaseId,
    string CaseCode,
    string Status,
    string PendingAmendmentReason,
    Guid AmendmentOpenedBy,
    DateTimeOffset AmendmentOpenedAt,
    bool AmendmentHasChanges,
    int RowVersion);

public sealed record OpenExamCaseAmendmentCommand(
    Guid ExamCaseId,
    string AmendmentReason,
    int? RowVersion = null,
    Guid? PractitionerId = null) : IRequest<Result<OpenExamCaseAmendmentResultDto>>;

internal sealed class OpenExamCaseAmendmentCommandValidator : AbstractValidator<OpenExamCaseAmendmentCommand>
{
    public OpenExamCaseAmendmentCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.AmendmentReason)
            .NotEmpty()
            .Must(r => r.Trim().Length >= 10)
            .WithMessage("Lý do mở đính chính phải có tối thiểu 10 ký tự.");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .When(x => x.RowVersion.HasValue)
            .WithMessage("rowVersion phải lớn hơn 0.");
    }
}

internal sealed class OpenExamCaseAmendmentCommandHandler(
    IConclusionRepository conclusionRepository,
    IPractitionerAuthorizer practitionerAuthorizer,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<OpenExamCaseAmendmentCommand, Result<OpenExamCaseAmendmentResultDto>>
{
    public async Task<Result<OpenExamCaseAmendmentResultDto>> Handle(
        OpenExamCaseAmendmentCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        var authResult = await ConclusionAuthorizationHelper.AuthorizeConcludingPractitionerAsync(
            currentUser,
            practitionerAuthorizer,
            request.PractitionerId,
            cancellationToken);

        if (authResult.IsFailure)
        {
            return authResult.Error;
        }

        var examCase = await conclusionRepository.GetCaseForConclusionAsync(request.ExamCaseId, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        var previousVersion = examCase.ConclusionVersions.FirstOrDefault(v => v.IsCurrent)
            ?? examCase.ConclusionVersions.OrderByDescending(v => v.VersionNo).FirstOrDefault();

        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            status = examCase.Status,
            currentVersionNo = previousVersion?.VersionNo,
            rowVersion = examCase.RowVersion
        }, KskJsonOptions.CamelCase);

        var openResult = examCase.OpenForAmendment(
            request.AmendmentReason,
            actorUserId.Value,
            clock.UtcNow,
            request.RowVersion);

        if (openResult.IsFailure)
        {
            return openResult.Error;
        }

        await conclusionRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "OPEN_AMENDMENT",
                EntitySchema: "ksk",
                EntityName: "exam_cases",
                EntityId: examCase.Id,
                Reason: examCase.PendingAmendmentReason,
                BeforeSnapshot: beforeSnapshot,
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    status = examCase.Status,
                    amendmentOpenedBy = examCase.AmendmentOpenedBy,
                    amendmentOpenedAt = examCase.AmendmentOpenedAt,
                    amendmentHasChanges = examCase.AmendmentHasChanges,
                    rowVersion = examCase.RowVersion
                }, KskJsonOptions.CamelCase)),
            cancellationToken);

        return new OpenExamCaseAmendmentResultDto(
            examCase.Id,
            examCase.CaseCode,
            examCase.Status,
            examCase.PendingAmendmentReason!,
            examCase.AmendmentOpenedBy!.Value,
            examCase.AmendmentOpenedAt!.Value,
            examCase.AmendmentHasChanges,
            examCase.RowVersion);
    }
}
