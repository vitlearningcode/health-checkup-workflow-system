using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Conclusion;

public sealed class CaseReadinessAndRuleEngineTests
{
    private static readonly Guid NoiTuanHoanId = Guid.Parse("00000003-0000-4000-8000-000000000002");
    private static readonly Guid MatId = Guid.Parse("00000003-0000-4000-8000-000000000012");
    private static readonly Guid SanPkId = Guid.Parse("00000003-0000-4000-8000-000000000011");

    private static readonly Dictionary<Guid, SpecialtyLookupDto> Specialties = new()
    {
        [NoiTuanHoanId] = new(NoiTuanHoanId, null, "NOI_TUAN_HOAN", "a. Tuần hoàn", true, 50000m, true, 2),
        [MatId] = new(MatId, null, "MAT", "Mắt", true, 60000m, true, 12),
        [SanPkId] = new(SanPkId, null, "SAN_PK", "Sản phụ khoa", true, 80000m, true, 11)
    };

    [Fact]
    public async Task ReadinessEvaluator_ShouldReportMissingVitalsStationsAndDiagnostics_Accurately()
    {
        var examCase = CreateBaseCase(ExamCaseStatuses.InProgress, ExamPurposeTypes.StudyOrWork, requiresVitals: true);
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = NoiTuanHoanId,
            IsRequired = true,
            Status = StationStatuses.Pending
        });
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = SanPkId,
            IsRequired = true,
            AllowExemption = true,
            Status = StationStatuses.Exempted
        });

        var diagSummary = new DiagnosticCaseReadinessSummaryDto(
            examCase.Id,
            TotalActiveOrdersCount: 1,
            TotalRequiredOrdersCount: 1,
            ResultedRequiredOrdersCount: 0,
            PendingRequiredOrdersCount: 1,
            PendingRequiredOrders:
            [
                new PendingRequiredDiagnosticDto(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "CLS_GLU",
                    "Định lượng Glucose máu đói",
                    "ORDERED")
            ],
            AbnormalOrders: []);

        var evaluator = new CaseReadinessEvaluator(
            new StubDiagnosticGateway(diagSummary, []),
            new StubSpecialtyLookup(Specialties));

        var result = await evaluator.EvaluateAsync(examCase);

        Assert.False(result.IsReady);
        Assert.True(result.MissingVitals);
        Assert.Single(result.MissingStations);
        Assert.Equal("a. Tuần hoàn", result.MissingStations[0].SpecialtyName);
        Assert.Single(result.MissingDiagnostics);
        Assert.Equal("Định lượng Glucose máu đói", result.MissingDiagnostics[0].ServiceName);
        Assert.Equal(2, result.TotalRequiredStations);
        Assert.Equal(1, result.CompletedOrExemptedRequiredStations);
        Assert.Equal(3, result.MissingSummary.Count);
    }

    [Fact]
    public async Task ReadinessEvaluator_ShouldPromoteInProgressToReadyForConclusion_AndIgnoreCancelledDiagnostics()
    {
        var examCase = CreateBaseCase(ExamCaseStatuses.InProgress, ExamPurposeTypes.Periodic, requiresVitals: true);
        examCase.VitalSign = new VitalSign
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            HeightCm = 170m,
            WeightKg = 65m,
            PhysicalClassification = 1
        };
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = NoiTuanHoanId,
            IsRequired = true,
            Status = StationStatuses.Completed,
            SpecialtyClassification = 2
        });
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = SanPkId,
            IsRequired = true,
            AllowExemption = true,
            Status = StationStatuses.Exempted
        });

        // All active required diagnostics resulted (cancelled order excluded from pending count).
        var diagSummary = new DiagnosticCaseReadinessSummaryDto(
            examCase.Id,
            TotalActiveOrdersCount: 1,
            TotalRequiredOrdersCount: 1,
            ResultedRequiredOrdersCount: 1,
            PendingRequiredOrdersCount: 0,
            PendingRequiredOrders: [],
            AbnormalOrders: []);

        var evaluator = new CaseReadinessEvaluator(
            new StubDiagnosticGateway(diagSummary, []),
            new StubSpecialtyLookup(Specialties));

        var readiness = await evaluator.EvaluateAndSyncStateAsync(examCase);

        Assert.True(readiness.IsReady);
        Assert.Empty(readiness.MissingSummary);
        Assert.Equal(ExamCaseStatuses.ReadyForConclusion, examCase.Status);
        Assert.Equal(ExamCaseStatuses.ReadyForConclusion, readiness.CaseStatus);
    }

    [Fact]
    public async Task ReadinessEvaluator_ShouldAllowNoVitalsWhenNotRequired_AndKeepAmendedStatus()
    {
        var examCase = CreateBaseCase(ExamCaseStatuses.Amended, ExamPurposeTypes.OnDemand, requiresVitals: false);
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = MatId,
            IsRequired = true,
            Status = StationStatuses.Completed
        });

        var diagSummary = new DiagnosticCaseReadinessSummaryDto(examCase.Id, 0, 0, 0, 0, [], []);
        var evaluator = new CaseReadinessEvaluator(
            new StubDiagnosticGateway(diagSummary, []),
            new StubSpecialtyLookup(Specialties));

        var readiness = await evaluator.EvaluateAndSyncStateAsync(examCase);

        Assert.True(readiness.IsReady);
        Assert.False(readiness.MissingVitals);
        Assert.Equal(ExamCaseStatuses.Amended, examCase.Status);
        Assert.True(examCase.AmendmentHasChanges);
    }

    [Fact]
    public void RuleEngine_ShouldPickWorstCaseClassification_ListDecidingSources_AndAggregateAbnormalHighlights()
    {
        var examCase = CreateBaseCase(ExamCaseStatuses.ReadyForConclusion, ExamPurposeTypes.Periodic, requiresVitals: true);
        examCase.VitalSign = new VitalSign
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            HeightCm = 170m,
            WeightKg = 80m,
            Bmi = 27.7m,
            SystolicBp = 148,
            DiastolicBp = 94,
            PhysicalClassification = 2
        };

        var paramDefId = Guid.NewGuid();
        var paramDef = new ClinicalParameterDef
        {
            Id = paramDefId,
            TemplateVersionId = examCase.TemplateVersionId,
            SpecialtyId = MatId,
            ParamCode = "MAT_SAC_GIAC",
            ParamName = "Sắc giác",
            DataType = ClinicalParameterDataTypes.Enum
        };

        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = NoiTuanHoanId,
            Status = StationStatuses.Completed,
            SpecialtyClassification = 1,
            SpecialtyConclusion = "Bình thường"
        });
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = MatId,
            Status = StationStatuses.Completed,
            SpecialtyClassification = 4,
            SpecialtyConclusion = "Giảm thị lực nặng",
            HasAbnormalFinding = true,
            Observations =
            [
                new ClinicalObservation
                {
                    Id = Guid.NewGuid(),
                    ParameterDefId = paramDefId,
                    ValueCode = "RED_GREEN",
                    AbnormalFlag = ClinicalAbnormalFlags.Abnormal
                }
            ]
        });
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = SanPkId,
            Status = StationStatuses.Exempted,
            SpecialtyClassification = 5 // Ignored because station is EXEMPTED
        });

        var orders = new List<DiagnosticOrderSummaryDto>
        {
            new(Guid.NewGuid(), examCase.Id, null, Guid.NewGuid(), "CLS_GLU", "BIOCHEMISTRY",
                "Định lượng Glucose máu đói", 0m, "mmol/L", "3.9 - 6.4 mmol/L",
                "PACKAGE_MANDATORY", true, "RESULTED", 8.2m, null, null, "HIGH",
                null, Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid(), DateTimeOffset.UtcNow)
        };

        var engine = new HealthClassificationRuleEngine(
        [
            new OnDemandSkipClassificationStrategy(),
            new RoutineWorstCaseClassificationStrategy()
        ]);

        var evaluation = engine.Evaluate(new HealthClassificationContext(
            examCase,
            Specialties,
            new Dictionary<Guid, ClinicalParameterDef> { [paramDefId] = paramDef },
            orders));

        Assert.True(evaluation.IsClassificationApplicable);
        Assert.Equal((short)4, evaluation.SuggestedClassification);
        Assert.Equal((short)2, evaluation.PhysicalClassification);
        Assert.Equal((short)4, evaluation.MaxSpecialtyClassification);

        var deciding = Assert.Single(evaluation.DecidingSources);
        Assert.Equal("MAT", deciding.SourceCode);
        Assert.Equal((short)4, deciding.Classification);

        Assert.Contains(evaluation.AbnormalHighlights, h => h.SourceType == "VITAL_SIGNS" && h.Code == "BMI");
        Assert.Contains(evaluation.AbnormalHighlights, h => h.SourceType == "VITAL_SIGNS" && h.Code == "BP");
        Assert.Contains(evaluation.AbnormalHighlights, h => h.SourceType == "CLINICAL_OBSERVATION" && h.Code == "MAT_SAC_GIAC");
        Assert.Contains(evaluation.AbnormalHighlights, h => h.SourceType == "DIAGNOSTIC_ORDER" && h.Code == "CLS_GLU");
    }

    [Fact]
    public void RuleEngine_OnDemand_ShouldSkipOverallClassification_AndReturnReason()
    {
        var examCase = CreateBaseCase(ExamCaseStatuses.ReadyForConclusion, ExamPurposeTypes.OnDemand, requiresVitals: false);
        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            SpecialtyId = MatId,
            Status = StationStatuses.Completed,
            SpecialtyClassification = 3
        });

        var engine = new HealthClassificationRuleEngine(
        [
            new OnDemandSkipClassificationStrategy(),
            new RoutineWorstCaseClassificationStrategy()
        ]);

        var evaluation = engine.Evaluate(new HealthClassificationContext(
            examCase,
            Specialties,
            new Dictionary<Guid, ClinicalParameterDef>(),
            []));

        Assert.False(evaluation.IsClassificationApplicable);
        Assert.Null(evaluation.SuggestedClassification);
        Assert.False(string.IsNullOrWhiteSpace(evaluation.SkipReason));
        Assert.Empty(evaluation.DecidingSources);
    }

    private static ExamCase CreateBaseCase(string status, string purposeType, bool requiresVitals) =>
        new()
        {
            Id = Guid.NewGuid(),
            CaseCode = "0004/GKSK-2026",
            TemplateVersionId = Guid.Parse("00000005-0000-4000-8000-000000000001"),
            TemplateVersion = new ExamTemplateVersion
            {
                Id = Guid.Parse("00000005-0000-4000-8000-000000000001"),
                FormCode = "TT25_PL24_MAU03_ADULT",
                ConclusionMode = ConclusionModes.Classification1To5
            },
            PurposeType = purposeType,
            RequiresVitals = requiresVitals,
            BillingStatus = CaseBillingStatuses.Paid,
            Status = status,
            Patient = new Patient
            {
                Id = Guid.NewGuid(),
                FullName = "Phạm Ngọc Bích Trâm",
                CitizenId = "089199004455",
                Gender = PatientGenders.Female,
                DateOfBirth = new DateOnly(1999, 7, 9)
            }
        };

    private sealed class StubDiagnosticGateway(
        DiagnosticCaseReadinessSummaryDto summary,
        IReadOnlyList<DiagnosticOrderSummaryDto> orders) : IDiagnosticOrderGateway
    {
        public Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(CreateInitialDiagnosticOrdersRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>([]));
        public Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(orders);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>>(new Dictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>());
        public Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(summary);
        public Task CancelPendingOrdersByExamCaseAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubSpecialtyLookup(Dictionary<Guid, SpecialtyLookupDto> map) : ISpecialtyLookup
    {
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(map.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(ids.Distinct().Where(map.ContainsKey).ToDictionary(id => id, id => map[id]));
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(map.TryGetValue(id, out var s) && s.IsLeaf && s.IsActive);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>(map.Values.ToList());
    }
}
