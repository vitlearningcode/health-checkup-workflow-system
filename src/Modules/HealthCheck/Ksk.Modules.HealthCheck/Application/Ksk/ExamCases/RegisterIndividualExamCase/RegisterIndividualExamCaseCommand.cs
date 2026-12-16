using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.RegisterIndividualExamCase;

public sealed record RegisterIndividualExamCaseCommand(
    Guid PatientId,
    string PurposeType,
    Guid? ServicePackageId,
    IReadOnlyList<Guid>? ExtraSpecialtyIds,
    IReadOnlyList<Guid>? ExtraDiagnosticServiceIds,
    bool? RequiresVitals,
    string? SubjectCategory,
    string? PaymentSource,
    string? ExamReason,
    GuardianSnapshotDto? GuardianSnapshot,
    string? PortraitImageUrl,
    MedicalHistoryPayloadDto? MedicalHistory,
    bool ConsentAccepted = true) : IRequest<Result<ExamCaseDetailDto>>;
