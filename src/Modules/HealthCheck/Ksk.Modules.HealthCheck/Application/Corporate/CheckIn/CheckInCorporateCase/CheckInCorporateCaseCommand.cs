using System.Text.Json;
using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.CheckIn.CheckInCorporateCase;

public sealed record CheckInCorporateCaseCommand(
    Guid ExamCaseId,
    MedicalHistoryPayloadDto? MedicalHistory,
    string? PortraitImageUrl = null) : IRequest<Result<ExamCaseDetailDto>>;

internal sealed class CheckInCorporateCaseCommandHandler(
    IExamCaseRepository examCaseRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IBillingGateway billingGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<CheckInCorporateCaseCommand, Result<ExamCaseDetailDto>>
{
    public async Task<Result<ExamCaseDetailDto>> Handle(
        CheckInCorporateCaseCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được nhân viên lễ tân đang thao tác.");
        }

        var examCase = await examCaseRepository.GetByIdWithDetailsAsync(request.ExamCaseId, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        var checkResult = examCase.ValidateCanCheckInCorporate();
        if (checkResult.IsFailure)
        {
            return checkResult.Error;
        }

        var orders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);
        var extraStations = examCase.Stations
            .Where(s => s.OrderSource != StationOrderSources.PackageMandatory)
            .Sum(s => s.PriceSnapshot);
        var extraDiagnostics = orders
            .Where(o => o.OrderSource != StationOrderSources.PackageMandatory && o.Status != "CANCELLED")
            .Sum(o => o.PriceSnapshot);
        var totalDebtAmount = examCase.PackagePriceSnapshot + extraStations + extraDiagnostics;

        var billingResult = await billingGateway.RecordCorporateDebtConfirmationAsync(
            examCase.Id,
            totalDebtAmount,
            actorUserId.Value,
            cancellationToken);

        if (billingResult.IsFailure)
        {
            return billingResult.Error;
        }

        var now = clock.UtcNow;
        var normalizedHistory = (request.MedicalHistory ?? MedicalHistoryPayloadDto.CreateDefault()).Normalize();
        var medicalHistoryJson = JsonSerializer.Serialize(normalizedHistory, KskJsonOptions.CamelCase);

        var transitionResult = examCase.CheckInCorporate(medicalHistoryJson, now, request.PortraitImageUrl);
        if (transitionResult.IsFailure)
        {
            return transitionResult.Error;
        }

        await examCaseRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "CHECK_IN_CORPORATE_CASE",
                EntitySchema: "ksk",
                EntityName: "exam_cases",
                EntityId: examCase.Id,
                Reason: $"Check-in khám đoàn ngày khám cho hồ sơ {examCase.CaseCode} — Biên nhận công nợ {billingResult.Value.ReceiptCode}",
                BeforeSnapshot: JsonSerializer.Serialize(new
                {
                    Status = ExamCaseStatuses.Registered,
                    BillingStatus = examCase.BillingStatus
                }, KskJsonOptions.CamelCase),
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    examCase.Status,
                    examCase.BillingStatus,
                    examCase.HistoryDeclaredAt,
                    ReceiptCode = billingResult.Value.ReceiptCode,
                    DebtAmount = billingResult.Value.Amount
                }, KskJsonOptions.CamelCase)),
            cancellationToken);

        var specialtyIds = examCase.Stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);

        return ExamCaseMapper.ToDetailDto(examCase, specialties, orders);
    }
}
