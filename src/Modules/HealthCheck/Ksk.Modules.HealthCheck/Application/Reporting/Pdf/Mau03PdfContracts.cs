using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Reporting.Pdf;

public sealed record Mau03PdfExportModel(
    ExamCase ExamCase,
    ConclusionVersion TargetVersion,
    PatientSnapshotDto PatientSnapshot,
    MedicalHistoryPayloadDto MedicalHistory,
    IReadOnlyDictionary<Guid, SpecialtyLookupDto> Specialties,
    IReadOnlyDictionary<Guid, ClinicalParameterDef> ParameterDefs,
    IReadOnlyDictionary<Guid, PractitionerLookupDto> Practitioners,
    IReadOnlyList<DiagnosticOrderSummaryDto> DiagnosticOrders);

public sealed record ExportedFileDto(
    byte[] Content,
    string FileName,
    string ContentType);

public interface IMau03PdfExportService
{
    byte[] GenerateMau03Pdf(Mau03PdfExportModel model);
}

public sealed record ExportExamCaseMau03PdfQuery(
    Guid ExamCaseId,
    Guid? VersionId = null) : IRequest<Result<ExportedFileDto>>;
