using System.Text.Json;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.ConcludeExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.OpenAmendment;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Conclusion;

public sealed class ConclusionAndAmendmentWorkflowTests
{
    private static readonly Guid ConcludingUserId = Guid.Parse("00000001-0000-4000-8000-000000000005");
    private static readonly Guid ConcludingPracId = Guid.Parse("00000002-0000-4000-8000-000000000002");
    private static readonly Guid NonConcludingUserId = Guid.Parse("00000001-0000-4000-8000-000000000006");
    private static readonly Guid MatId = Guid.Parse("00000003-0000-4000-8000-000000000012");

    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(7)));
    private readonly HealthClassificationRuleEngine _ruleEngine = new(
    [
        new OnDemandSkipClassificationStrategy(),
        new RoutineWorstCaseClassificationStrategy()
    ]);
    private readonly StubSpecialtyLookup _specialtyLookup = new(new Dictionary<Guid, SpecialtyLookupDto>
    {
        [MatId] = new(MatId, null, "MAT", "Mắt", true, 60000m, true, 12)
    });
    private readonly StubDiagnosticGateway _diagGateway = new();

    [Fact]
    public async Task ConcludeV1_ShouldRefreshPatientSnapshot_LockCase_AndWriteAuditLog()
    {
        var examCase = CreateReadyCase();
        examCase.Patient.WorkplaceName = "Công ty Mới Cập Nhật";
        var repo = new InMemoryConclusionRepository(examCase);
        var audit = new RecordingAuditLogWriter();

        var handler = CreateConcludeHandler(repo, audit, ConcludingUserId, canConclude: true);

        var result = await handler.Handle(
            new ConcludeExamCaseCommand(
                examCase.Id,
                FinalClassification: 2,
                OverrideReason: null,
                CurrentDiseasesSummary: "Cận thị nhẹ 1.0D",
                Recommendations: "Đeo kính khi làm việc",
                StructuredConclusionJson: null,
                ValidUntilDate: null,
                RowVersion: 1),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal((short)1, result.Value.VersionNo);
        Assert.True(result.Value.IsCurrent);
        Assert.Null(result.Value.SupersedesId);
        Assert.Equal((short)2, result.Value.SuggestedClassification);
        Assert.Equal((short)2, result.Value.FinalClassification);
        Assert.Equal(ExamCaseStatuses.ConcludedLocked, examCase.Status);
        Assert.Equal(2, examCase.RowVersion);
        var refreshedSnapshot = JsonSerializer.Deserialize<PatientSnapshotDto>(examCase.PatientSnapshotJson, KskJsonOptions.CamelCase);
        Assert.NotNull(refreshedSnapshot);
        Assert.Equal("Công ty Mới Cập Nhật", refreshedSnapshot!.WorkplaceName);
        Assert.Equal(new DateOnly(2027, 12, 21), examCase.ValidUntilDate);
        Assert.Contains(audit.Entries, a => a.Action == "CONCLUDE_CASE" && a.EntityId == examCase.Id);
    }

    [Fact]
    public async Task ConcludeV1_ShouldRequireOverrideReasonAtLeast10Chars_WhenDifferingFromSuggested()
    {
        var examCase = CreateReadyCase();
        var repo = new InMemoryConclusionRepository(examCase);
        var audit = new RecordingAuditLogWriter();
        var handler = CreateConcludeHandler(repo, audit, ConcludingUserId, canConclude: true);

        var shortReasonResult = await handler.Handle(
            new ConcludeExamCaseCommand(
                examCase.Id,
                FinalClassification: 1, // Suggested is 2
                OverrideReason: "Ngắn quá",
                CurrentDiseasesSummary: null,
                Recommendations: null,
                StructuredConclusionJson: null,
                ValidUntilDate: null,
                RowVersion: 1),
            CancellationToken.None);

        Assert.True(shortReasonResult.IsFailure);
        Assert.Equal("Conclusion.OverrideReasonRequired", shortReasonResult.Error.Code);

        var validOverrideResult = await handler.Handle(
            new ConcludeExamCaseCommand(
                examCase.Id,
                FinalClassification: 1,
                OverrideReason: "Kết quả đo lại bằng máy chuẩn xác nhận đạt Loại I",
                CurrentDiseasesSummary: "Sức khỏe tốt",
                Recommendations: "Khám định kỳ hằng năm",
                StructuredConclusionJson: null,
                ValidUntilDate: null,
                RowVersion: 1),
            CancellationToken.None);

        Assert.True(validOverrideResult.IsSuccess);
        Assert.Equal((short)1, validOverrideResult.Value.FinalClassification);
        Assert.Equal((short)2, validOverrideResult.Value.SuggestedClassification);
    }

    [Fact]
    public async Task Conclude_ShouldBlockPractitionerWithoutCanConcludeKsk_AndStaleRowVersion()
    {
        var examCase = CreateReadyCase();
        var repo = new InMemoryConclusionRepository(examCase);
        var audit = new RecordingAuditLogWriter();

        var unauthorizedHandler = CreateConcludeHandler(repo, audit, NonConcludingUserId, canConclude: false);
        var forbiddenResult = await unauthorizedHandler.Handle(
            new ConcludeExamCaseCommand(examCase.Id, 2, null, null, null, null, null, RowVersion: 1),
            CancellationToken.None);

        Assert.True(forbiddenResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, forbiddenResult.Error.Type);
        Assert.Equal("Iam.CannotConcludeKsk", forbiddenResult.Error.Code);

        var authorizedHandler = CreateConcludeHandler(repo, audit, ConcludingUserId, canConclude: true);
        var conflictResult = await authorizedHandler.Handle(
            new ConcludeExamCaseCommand(examCase.Id, 2, null, null, null, null, null, RowVersion: 99),
            CancellationToken.None);

        Assert.True(conflictResult.IsFailure);
        Assert.Equal(ErrorType.Conflict, conflictResult.Error.Type);
        Assert.Equal("ExamCase.ConcurrencyConflict", conflictResult.Error.Code);
    }

    [Fact]
    public async Task FullAmendmentWorkflow_ShouldCreateV2SupersedingV1_WithoutOverwritingV1OrSnapshot()
    {
        var examCase = CreateReadyCase();
        var repo = new InMemoryConclusionRepository(examCase);
        var audit = new RecordingAuditLogWriter();

        var concludeHandler = CreateConcludeHandler(repo, audit, ConcludingUserId, canConclude: true);
        var amendHandler = new OpenExamCaseAmendmentCommandHandler(
            repo,
            new StubAuthorizer(ConcludingPracId, ConcludingUserId, canConclude: true),
            audit,
            new FakeCurrentUser(ConcludingUserId, [KskRoles.ConcludingDoctor]),
            _clock);

        // 1. Conclude v1
        var v1Result = await concludeHandler.Handle(
            new ConcludeExamCaseCommand(examCase.Id, 2, null, "Cận thị nhẹ", "Theo dõi", null, null, RowVersion: 1),
            CancellationToken.None);
        Assert.True(v1Result.IsSuccess);
        var v1Entity = examCase.ConclusionVersions.Single();
        var frozenSnapshotAfterV1 = examCase.PatientSnapshotJson;
        var parsedAfterV1 = JsonSerializer.Deserialize<PatientSnapshotDto>(frozenSnapshotAfterV1, KskJsonOptions.CamelCase);
        Assert.Equal("Công ty TNHH Cửu Long", parsedAfterV1?.WorkplaceName);

        // 2. Reject short amendment reason (< 10 chars)
        var badAmend = await amendHandler.Handle(
            new OpenExamCaseAmendmentCommand(examCase.Id, "Sửa lại", RowVersion: examCase.RowVersion),
            CancellationToken.None);
        Assert.True(badAmend.IsFailure);
        Assert.Equal("ExamCase.InvalidAmendmentReason", badAmend.Error.Code);

        // 3. Open amendment legitimately
        const string reason = "Cập nhật kết quả xét nghiệm đường huyết đói mới phát sinh";
        var openAmend = await amendHandler.Handle(
            new OpenExamCaseAmendmentCommand(examCase.Id, reason, RowVersion: examCase.RowVersion),
            CancellationToken.None);
        Assert.True(openAmend.IsSuccess);
        Assert.Equal(ExamCaseStatuses.Amended, examCase.Status);
        Assert.False(examCase.AmendmentHasChanges);
        Assert.Contains(audit.Entries, a => a.Action == "OPEN_AMENDMENT");

        // 4. Reject no-op re-conclusion
        var noOpV2 = await concludeHandler.Handle(
            new ConcludeExamCaseCommand(examCase.Id, 2, null, "Cận thị nhẹ", "Theo dõi", null, null, RowVersion: examCase.RowVersion),
            CancellationToken.None);
        Assert.True(noOpV2.IsFailure);
        Assert.Equal("Conclusion.NoAmendmentChanges", noOpV2.Error.Code);

        // 5. Mutate live patient name AFTER v1 lock to verify v2 does NOT rewrite frozen patient snapshot
        examCase.Patient.WorkplaceName = "Công ty Đã Thay Đổi Sau Khi Khóa";

        // 6. Conclude v2 with updated diseases & classification override
        var v2Result = await concludeHandler.Handle(
            new ConcludeExamCaseCommand(
                examCase.Id,
                FinalClassification: 3,
                OverrideReason: "Bổ sung chẩn đoán tăng đường huyết đói sau rà soát",
                CurrentDiseasesSummary: "Cận thị nhẹ, tăng đường huyết đói",
                Recommendations: "Làm xét nghiệm HbA1c",
                StructuredConclusionJson: null,
                ValidUntilDate: null,
                RowVersion: examCase.RowVersion),
            CancellationToken.None);

        Assert.True(v2Result.IsSuccess);
        Assert.Equal((short)2, v2Result.Value.VersionNo);
        Assert.True(v2Result.Value.IsCurrent);
        Assert.Equal(v1Entity.Id, v2Result.Value.SupersedesId);
        Assert.Equal(reason, v2Result.Value.AmendmentReason);
        Assert.Equal(ExamCaseStatuses.ConcludedLocked, examCase.Status);
        Assert.Null(examCase.PendingAmendmentReason);
        Assert.False(examCase.AmendmentHasChanges);

        // v1 historical data untouched, only IsCurrent flipped to false
        Assert.False(v1Entity.IsCurrent);
        Assert.Equal((short)2, v1Entity.FinalClassification);
        Assert.Equal("Cận thị nhẹ", v1Entity.CurrentDiseasesSummary);
        Assert.Equal(frozenSnapshotAfterV1, examCase.PatientSnapshotJson);
        Assert.Contains(audit.Entries, a => a.Action == "CONCLUDE_AMENDMENT");
    }

    private ConcludeExamCaseCommandHandler CreateConcludeHandler(
        InMemoryConclusionRepository repo,
        RecordingAuditLogWriter audit,
        Guid userId,
        bool canConclude) =>
        new(
            repo,
            new CaseReadinessEvaluator(_diagGateway, _specialtyLookup),
            _ruleEngine,
            new StubAuthorizer(ConcludingPracId, userId, canConclude),
            _specialtyLookup,
            _diagGateway,
            audit,
            new FakeCurrentUser(userId, [KskRoles.ConcludingDoctor]),
            _clock);

    private static ExamCase CreateReadyCase()
    {
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            CitizenIdType = CitizenIdTypes.Cccd,
            NationalityCode = "VN",
            CitizenId = "089199004455",
            FullName = "Phạm Ngọc Bích Trâm",
            DateOfBirth = new DateOnly(1999, 7, 9),
            Gender = PatientGenders.Female,
            CurrentProvince = "Tỉnh An Giang",
            CurrentWard = "Phường Mỹ Bình",
            WorkplaceName = "Công ty TNHH Cửu Long"
        };

        var caseId = Guid.NewGuid();
        var examCase = new ExamCase
        {
            Id = caseId,
            CaseCode = "0004/GKSK-2026",
            PatientId = patient.Id,
            Patient = patient,
            PatientSnapshotJson = """{"citizenIdType":"CCCD","nationalityCode":"VN","citizenId":"089199004455","fullName":"Phạm Ngọc Bích Trâm","dateOfBirth":"1999-07-09","gender":"FEMALE","workplaceName":"Công ty TNHH Cửu Long"}""",
            TemplateVersionId = Guid.Parse("00000005-0000-4000-8000-000000000001"),
            TemplateVersion = new ExamTemplateVersion
            {
                Id = Guid.Parse("00000005-0000-4000-8000-000000000001"),
                FormCode = "TT25_PL24_MAU03_ADULT",
                ConclusionMode = ConclusionModes.Classification1To5
            },
            PurposeType = ExamPurposeTypes.StudyOrWork,
            RequiresVitals = true,
            BillingStatus = CaseBillingStatuses.Paid,
            Status = ExamCaseStatuses.ReadyForConclusion,
            RowVersion = 1,
            VitalSign = new VitalSign
            {
                Id = Guid.NewGuid(),
                ExamCaseId = caseId,
                HeightCm = 160m,
                WeightKg = 52m,
                PhysicalClassification = 1
            }
        };

        examCase.Stations.Add(new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseId,
            SpecialtyId = MatId,
            IsRequired = true,
            Status = StationStatuses.Completed,
            SpecialtyClassification = 2,
            SpecialtyConclusion = "Cận thị nhẹ"
        });

        return examCase;
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
    }

    private sealed class FakeCurrentUser(Guid userId, IReadOnlyList<string> roles) : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid? UserId => userId;
        public string? Username => "bs.noi01";
        public IReadOnlyList<string> Roles => roles;
        public string? IpAddress => "127.0.0.1";
        public string? TraceId => "conclusion-test";
        public bool IsInRole(string role) => roles.Contains(role);
    }

    private sealed class StubAuthorizer(Guid pracId, Guid userId, bool canConclude) : IPractitionerAuthorizer
    {
        private readonly AuthorizedPractitionerDto _dto = new(pracId, userId, "BS-001", "BS. Tuấn", "BS CKII", "001829/AG-GPHN", new DateOnly(2033, 6, 1), canConclude);
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeActiveLicenseAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeSpecialtyStationAsync(Guid userAccountId, Guid targetSpecialtyId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeConclusionAsync(Guid userAccountId, CancellationToken cancellationToken = default) =>
            canConclude
                ? Task.FromResult(Result.Success(_dto))
                : Task.FromResult(Result<AuthorizedPractitionerDto>.Failure(Error.Forbidden("Iam.CannotConcludeKsk", "Không có quyền kết luận")));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizePractitionerByIdAsync(Guid practitionerId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<IReadOnlySet<Guid>>> GetAuthorizedLeafSpecialtyIdsAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success<IReadOnlySet<Guid>>(new HashSet<Guid>()));
    }

    private sealed class StubSpecialtyLookup(Dictionary<Guid, SpecialtyLookupDto> map) : ISpecialtyLookup
    {
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(map.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(ids.Distinct().Where(map.ContainsKey).ToDictionary(id => id, id => map[id]));
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>(map.Values.ToList());
    }

    private sealed class StubDiagnosticGateway : IDiagnosticOrderGateway
    {
        public Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(CreateInitialDiagnosticOrdersRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>([]));
        public Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DiagnosticOrderSummaryDto>>([]);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>>(new Dictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>());
        public Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DiagnosticCaseReadinessSummaryDto(examCaseId, 0, 0, 0, 0, [], []));
        public Task CancelPendingOrdersByExamCaseAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryConclusionRepository(ExamCase examCase) : IConclusionRepository
    {
        public Task<IReadOnlyList<ExamCase>> ListQueueCasesAsync(ConclusionQueueFilter filter, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ExamCase>>([examCase]);
        public Task<ExamCase?> GetCaseForConclusionAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(examCase.Id == examCaseId ? examCase : null);
        public Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(Guid templateVersionId, string? patientGender, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ClinicalParameterDef>>([]);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<ClinicalParameterDef>>> GetTemplateParametersByTemplateIdsAsync(IReadOnlyCollection<Guid> templateVersionIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<ClinicalParameterDef>>>(new Dictionary<Guid, IReadOnlyList<ClinicalParameterDef>>());
        public Task<IReadOnlyList<AuditLog>> ListAuditLogsByEntityIdsAsync(IReadOnlyCollection<Guid> entityIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AuditLog>>([]);
        public Task<bool> PatientExistsAsync(Guid patientId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
        public Task SupersedeAndInsertConclusionAsync(ConclusionVersion? previousCurrentVersion, ConclusionVersion newVersion, CancellationToken cancellationToken = default)
        {
            if (previousCurrentVersion is not null)
            {
                previousCurrentVersion.IsCurrent = false;
            }

            examCase.ConclusionVersions.Add(newVersion);
            return Task.CompletedTask;
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class RecordingAuditLogWriter : IAuditLogWriter
    {
        public List<AuditLogEntry> Entries { get; } = [];
        public Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }
}
