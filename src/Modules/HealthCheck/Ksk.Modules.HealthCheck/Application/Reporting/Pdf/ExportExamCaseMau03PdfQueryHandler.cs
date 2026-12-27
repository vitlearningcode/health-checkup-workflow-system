using System.Text.Json;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Reporting.Pdf;

internal sealed class ExportExamCaseMau03PdfQueryHandler(
    IConclusionRepository conclusionRepository,
    ISpecialtyLookup specialtyLookup,
    IPractitionerLookup practitionerLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IMau03PdfExportService pdfExportService)
    : IRequestHandler<ExportExamCaseMau03PdfQuery, Result<ExportedFileDto>>
{
    public async Task<Result<ExportedFileDto>> Handle(
        ExportExamCaseMau03PdfQuery request,
        CancellationToken cancellationToken)
    {
        var examCase = await conclusionRepository.GetCaseForConclusionAsync(request.ExamCaseId, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        if (examCase.ConclusionVersions.Count == 0)
        {
            return Error.Unprocessable(
                "Report.ConclusionMissing",
                $"Hồ sơ '{examCase.CaseCode}' chưa có phiên bản kết luận nào để xuất Giấy khám sức khỏe Mẫu 03.");
        }

        var targetVersion = request.VersionId.HasValue
            ? examCase.ConclusionVersions.FirstOrDefault(v => v.Id == request.VersionId.Value)
            : examCase.ConclusionVersions.FirstOrDefault(v => v.IsCurrent)
              ?? examCase.ConclusionVersions.OrderByDescending(v => v.VersionNo).FirstOrDefault();

        if (targetVersion is null)
        {
            return Error.NotFound(
                "Conclusion.VersionNotFound",
                $"Không tìm thấy phiên bản kết luận '{request.VersionId}' của hồ sơ '{examCase.CaseCode}'.");
        }

        if (!request.VersionId.HasValue && examCase.Status != ExamCaseStatuses.ConcludedLocked)
        {
            return Error.Unprocessable(
                "Report.CaseNotLocked",
                $"Chỉ xuất bản PDF chính thức khi hồ sơ ở trạng thái CONCLUDED_LOCKED (hiện tại: '{examCase.Status}').");
        }

        // Always read frozen patient snapshot JSON (never live ksk.patients)
        var patientSnapshot = DeserializePatientSnapshot(examCase.PatientSnapshotJson)
            ?? PatientSnapshotDto.FromPatient(examCase.Patient);

        var medicalHistory = DeserializeMedicalHistory(examCase.MedicalHistoryJson)
            ?? MedicalHistoryPayloadDto.CreateDefault();

        var stationSpecialtyIds = examCase.Stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialtyMap = (await specialtyLookup.GetByIdsAsync(stationSpecialtyIds, cancellationToken))
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        var parentIds = specialtyMap.Values
            .Where(s => s.ParentSpecialtyId.HasValue && !specialtyMap.ContainsKey(s.ParentSpecialtyId.Value))
            .Select(s => s.ParentSpecialtyId!.Value)
            .Distinct()
            .ToArray();

        if (parentIds.Length > 0)
        {
            var parents = await specialtyLookup.GetByIdsAsync(parentIds, cancellationToken);
            foreach (var p in parents)
            {
                specialtyMap[p.Key] = p.Value;
            }
        }

        var paramDefs = (await conclusionRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            patientSnapshot.Gender,
            cancellationToken)).ToDictionary(p => p.Id);

        var diagnosticOrders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);

        var practitionerIds = examCase.Stations
            .Where(s => s.PractitionerId.HasValue)
            .Select(s => s.PractitionerId!.Value)
            .Concat(diagnosticOrders.Where(d => d.ResultedBy.HasValue).Select(d => d.ResultedBy!.Value))
            .Append(targetVersion.ConcludedBy)
            .Concat(targetVersion.ApprovedBy.HasValue ? [targetVersion.ApprovedBy.Value] : [])
            .Concat(examCase.VitalSign is not null ? [examCase.VitalSign.RecordedBy] : [])
            .Distinct()
            .ToArray();

        var practitioners = await practitionerLookup.GetByIdsAsync(practitionerIds, cancellationToken);

        var model = new Mau03PdfExportModel(
            examCase,
            targetVersion,
            patientSnapshot,
            medicalHistory,
            specialtyMap,
            paramDefs,
            practitioners,
            diagnosticOrders);

        var bytes = pdfExportService.GenerateMau03Pdf(model);
        var safeCode = examCase.CaseCode.Replace('/', '-').Replace('\\', '-');
        var fileName = $"GKSK_Mau03_{safeCode}_v{targetVersion.VersionNo}.pdf";

        return new ExportedFileDto(bytes, fileName, "application/pdf");
    }

    private static PatientSnapshotDto? DeserializePatientSnapshot(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PatientSnapshotDto>(json, KskJsonOptions.CamelCase);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static MedicalHistoryPayloadDto? DeserializeMedicalHistory(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<MedicalHistoryPayloadDto>(json, KskJsonOptions.CamelCase)?.Normalize();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
