using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Dtos;

public sealed record StationExecutionDto(
    Guid Id,
    Guid ExamCaseId,
    Guid SpecialtyId,
    string SpecialtyCode,
    string SpecialtyName,
    string OrderSource,
    decimal PriceSnapshot,
    bool IsRequired,
    bool AllowExemption,
    string Status,
    string? ExemptionReason,
    string? SpecialtyConclusion,
    short? SpecialtyClassification,
    bool HasAbnormalFinding,
    Guid OrderedBy,
    DateTimeOffset OrderedAt,
    Guid? PractitionerId,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    int RowVersion = 1);

public sealed record ExamCaseListItemDto(
    Guid Id,
    string CaseCode,
    Guid PatientId,
    string PatientFullName,
    string CitizenId,
    DateOnly DateOfBirth,
    string Gender,
    string? PhoneNumber,
    Guid TemplateVersionId,
    string TemplateFormCode,
    Guid? ServicePackageId,
    string? ServicePackageName,
    Guid? CorporateContractId,
    string ExamMode,
    string PurposeType,
    bool RequiresVitals,
    string BillingStatus,
    string Status,
    decimal PackagePriceSnapshot,
    decimal ExtraStationsAmount,
    decimal ExtraDiagnosticsAmount,
    decimal TotalAmount,
    DateTimeOffset RegisteredAt);

public sealed record ExamCaseDetailDto(
    Guid Id,
    string CaseCode,
    Guid PatientId,
    string PatientSnapshotJson,
    string? GuardianSnapshotJson,
    string? PortraitImageUrl,
    Guid TemplateVersionId,
    string TemplateFormCode,
    string TemplateTitle,
    Guid? ServicePackageId,
    string? ServicePackageName,
    Guid? CorporateContractId,
    string ExamMode,
    string PurposeType,
    bool RequiresVitals,
    string? SubjectCategory,
    string? PaymentSource,
    string? ExamReason,
    string MedicalHistoryJson,
    DateTimeOffset? HistoryDeclaredAt,
    bool ConsentAccepted,
    decimal PackagePriceSnapshot,
    decimal ExtraStationsAmount,
    decimal ExtraDiagnosticsAmount,
    decimal TotalAmount,
    string BillingStatus,
    string Status,
    string? CancelReason,
    Guid RegisteredBy,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? ConcludedAt,
    DateOnly? ValidUntilDate,
    int RowVersion,
    IReadOnlyList<StationExecutionDto> Stations,
    IReadOnlyList<DiagnosticOrderSummaryDto> DiagnosticOrders,
    VitalSignsDto? VitalSigns = null);

internal static class ExamCaseMapper
{
    public static ExamCaseListItemDto ToListItemDto(
        ExamCase examCase,
        IReadOnlyList<DiagnosticOrderSummaryDto> diagnosticOrders)
    {
        var extraStations = examCase.Stations
            .Where(s => s.OrderSource != StationOrderSources.PackageMandatory)
            .Sum(s => s.PriceSnapshot);

        var extraDiagnostics = diagnosticOrders
            .Where(o => o.OrderSource != StationOrderSources.PackageMandatory &&
                        o.Status != "CANCELLED")
            .Sum(o => o.PriceSnapshot);

        return new ExamCaseListItemDto(
            examCase.Id,
            examCase.CaseCode,
            examCase.PatientId,
            examCase.Patient.FullName,
            examCase.Patient.CitizenId,
            examCase.Patient.DateOfBirth,
            examCase.Patient.Gender,
            examCase.Patient.PhoneNumber,
            examCase.TemplateVersionId,
            examCase.TemplateVersion.FormCode,
            examCase.ServicePackageId,
            examCase.ServicePackage?.PackageName,
            examCase.CorporateContractId,
            examCase.ExamMode,
            examCase.PurposeType,
            examCase.RequiresVitals,
            examCase.BillingStatus,
            examCase.Status,
            examCase.PackagePriceSnapshot,
            extraStations,
            extraDiagnostics,
            examCase.PackagePriceSnapshot + extraStations + extraDiagnostics,
            examCase.RegisteredAt);
    }

    public static ExamCaseDetailDto ToDetailDto(
        ExamCase examCase,
        IReadOnlyDictionary<Guid, SpecialtyLookupDto> specialties,
        IReadOnlyList<DiagnosticOrderSummaryDto> diagnosticOrders)
    {
        var stationDtos = examCase.Stations
            .OrderBy(s => s.OrderedAt)
            .ThenBy(s => specialties.TryGetValue(s.SpecialtyId, out var spec) ? spec.Code : string.Empty)
            .Select(s =>
            {
                specialties.TryGetValue(s.SpecialtyId, out var spec);
                return new StationExecutionDto(
                    s.Id,
                    s.ExamCaseId,
                    s.SpecialtyId,
                    spec?.Code ?? string.Empty,
                    spec?.Name ?? string.Empty,
                    s.OrderSource,
                    s.PriceSnapshot,
                    s.IsRequired,
                    s.AllowExemption,
                    s.Status,
                    s.ExemptionReason,
                    s.SpecialtyConclusion,
                    s.SpecialtyClassification,
                    s.HasAbnormalFinding,
                    s.OrderedBy,
                    s.OrderedAt,
                    s.PractitionerId,
                    s.StartedAt,
                    s.CompletedAt,
                    s.RowVersion);
            })
            .ToList();

        var extraStations = examCase.Stations
            .Where(s => s.OrderSource != StationOrderSources.PackageMandatory)
            .Sum(s => s.PriceSnapshot);

        var extraDiagnostics = diagnosticOrders
            .Where(o => o.OrderSource != StationOrderSources.PackageMandatory &&
                        o.Status != "CANCELLED")
            .Sum(o => o.PriceSnapshot);

        return new ExamCaseDetailDto(
            examCase.Id,
            examCase.CaseCode,
            examCase.PatientId,
            examCase.PatientSnapshotJson,
            examCase.GuardianSnapshotJson,
            examCase.PortraitImageUrl,
            examCase.TemplateVersionId,
            examCase.TemplateVersion.FormCode,
            examCase.TemplateVersion.Title,
            examCase.ServicePackageId,
            examCase.ServicePackage?.PackageName,
            examCase.CorporateContractId,
            examCase.ExamMode,
            examCase.PurposeType,
            examCase.RequiresVitals,
            examCase.SubjectCategory,
            examCase.PaymentSource,
            examCase.ExamReason,
            examCase.MedicalHistoryJson,
            examCase.HistoryDeclaredAt,
            examCase.ConsentAccepted,
            examCase.PackagePriceSnapshot,
            extraStations,
            extraDiagnostics,
            examCase.PackagePriceSnapshot + extraStations + extraDiagnostics,
            examCase.BillingStatus,
            examCase.Status,
            examCase.CancelReason,
            examCase.RegisteredBy,
            examCase.RegisteredAt,
            examCase.ConcludedAt,
            examCase.ValidUntilDate,
            examCase.RowVersion,
            stationDtos,
            diagnosticOrders,
            examCase.VitalSign is null ? null : VitalSignsMapper.ToDto(examCase.VitalSign));
    }
}
