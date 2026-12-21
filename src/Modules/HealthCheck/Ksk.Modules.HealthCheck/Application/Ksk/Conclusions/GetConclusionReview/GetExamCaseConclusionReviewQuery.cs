using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.GetConclusionReview;

public sealed record GetExamCaseConclusionReviewQuery(Guid ExamCaseId)
    : IRequest<Result<ExamCaseConclusionReviewDto>>;

internal sealed class GetExamCaseConclusionReviewQueryHandler(
    IConclusionRepository conclusionRepository,
    ICaseReadinessEvaluator readinessEvaluator,
    IHealthClassificationRuleEngine ruleEngine,
    ISpecialtyLookup specialtyLookup,
    IPractitionerLookup practitionerLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway)
    : IRequestHandler<GetExamCaseConclusionReviewQuery, Result<ExamCaseConclusionReviewDto>>
{
    public async Task<Result<ExamCaseConclusionReviewDto>> Handle(
        GetExamCaseConclusionReviewQuery request,
        CancellationToken cancellationToken)
    {
        var examCase = await conclusionRepository.GetCaseForConclusionAsync(request.ExamCaseId, cancellationToken);
        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        var specialtyIds = examCase.Stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);

        var paramDefsList = await conclusionRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            examCase.Patient.Gender,
            cancellationToken);

        var paramDefMap = paramDefsList.ToDictionary(p => p.Id);
        var paramsBySpecialty = paramDefsList
            .GroupBy(p => p.SpecialtyId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ClinicalParameterDef>)g.ToList());

        var diagnosticOrders = await diagnosticOrderGateway.GetByExamCaseIdAsync(examCase.Id, cancellationToken);
        var readiness = await readinessEvaluator.EvaluateAsync(examCase, cancellationToken);
        var ruleEvaluation = ruleEngine.Evaluate(new HealthClassificationContext(
            examCase,
            specialties,
            paramDefMap,
            diagnosticOrders));

        var practitionerIds = examCase.Stations
            .Where(s => s.PractitionerId.HasValue)
            .Select(s => s.PractitionerId!.Value)
            .Concat(examCase.ConclusionVersions.Select(v => v.ConcludedBy))
            .Concat(examCase.ConclusionVersions.Where(v => v.ApprovedBy.HasValue).Select(v => v.ApprovedBy!.Value))
            .Concat(examCase.VitalSign is not null ? [examCase.VitalSign.RecordedBy] : [])
            .Distinct()
            .ToArray();

        var practitioners = await practitionerLookup.GetByIdsAsync(practitionerIds, cancellationToken);

        VitalSignsDto? vitalDto = null;
        if (examCase.VitalSign is not null)
        {
            practitioners.TryGetValue(examCase.VitalSign.RecordedBy, out var nurse);
            vitalDto = VitalSignsMapper.ToDto(examCase.VitalSign, nurse);
        }

        var stationDtos = examCase.Stations
            .OrderBy(s => specialties.TryGetValue(s.SpecialtyId, out var spec) ? spec.Code : string.Empty, StringComparer.Ordinal)
            .ThenBy(s => s.OrderedAt)
            .Select(s =>
            {
                specialties.TryGetValue(s.SpecialtyId, out var spec);
                PractitionerLookupDto? prac = null;
                if (s.PractitionerId.HasValue)
                {
                    practitioners.TryGetValue(s.PractitionerId.Value, out prac);
                }

                var specParams = paramsBySpecialty.TryGetValue(s.SpecialtyId, out var list)
                    ? list
                    : [];

                return ConclusionMapper.ToReviewStationDto(s, spec, prac, specParams);
            })
            .ToList();

        var versionDtos = examCase.ConclusionVersions
            .OrderByDescending(v => v.VersionNo)
            .Select(v => ConclusionMapper.ToDto(v, practitioners))
            .ToList();

        return new ExamCaseConclusionReviewDto(
            examCase.Id,
            examCase.CaseCode,
            examCase.PatientId,
            examCase.PatientSnapshotJson,
            PatientMapper.ToDto(examCase.Patient),
            examCase.GuardianSnapshotJson,
            examCase.PortraitImageUrl,
            examCase.TemplateVersionId,
            examCase.TemplateVersion.FormCode,
            examCase.TemplateVersion.Title,
            examCase.TemplateVersion.ConclusionMode ?? ConclusionModes.Classification1To5,
            examCase.ServicePackageId,
            examCase.ServicePackage?.PackageName,
            examCase.CorporateContractId,
            examCase.CorporateContract?.ContractCode,
            examCase.CorporateContract?.CompanyName,
            examCase.ExamMode,
            examCase.PurposeType,
            examCase.RequiresVitals,
            examCase.SubjectCategory,
            examCase.PaymentSource,
            examCase.ExamReason,
            examCase.MedicalHistoryJson,
            examCase.HistoryDeclaredAt,
            examCase.BillingStatus,
            examCase.Status,
            examCase.PendingAmendmentReason,
            examCase.AmendmentOpenedBy,
            examCase.AmendmentOpenedAt,
            examCase.AmendmentHasChanges,
            examCase.RegisteredAt,
            examCase.ConcludedAt,
            examCase.ValidUntilDate,
            examCase.RowVersion,
            vitalDto,
            stationDtos,
            diagnosticOrders,
            readiness,
            ruleEvaluation,
            versionDtos);
    }
}
