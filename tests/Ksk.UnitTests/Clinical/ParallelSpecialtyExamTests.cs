using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.BatchExamineInternalMedicine;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExemptStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ReopenStation;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Clinical;

public sealed class ParallelSpecialtyExamTests
{
    private static readonly Guid TemplateId = Guid.Parse("00000005-0000-4000-8000-000000000001");
    private static readonly Guid NoiParentId = Guid.Parse("00000003-0000-4000-8000-000000000001");
    private static readonly Guid[] NoiChildIds =
    [
        Guid.Parse("00000003-0000-4000-8000-000000000002"),
        Guid.Parse("00000003-0000-4000-8000-000000000003"),
        Guid.Parse("00000003-0000-4000-8000-000000000004"),
        Guid.Parse("00000003-0000-4000-8000-000000000005"),
        Guid.Parse("00000003-0000-4000-8000-000000000006"),
        Guid.Parse("00000003-0000-4000-8000-000000000007"),
        Guid.Parse("00000003-0000-4000-8000-000000000008"),
        Guid.Parse("00000003-0000-4000-8000-000000000009")
    ];
    private static readonly Guid SanPkId = Guid.Parse("00000003-0000-4000-8000-000000000011");

    private static readonly Guid BsNoiUserId = Guid.Parse("00000001-0000-4000-8000-000000000005");
    private static readonly Guid BsNoiPracId = Guid.Parse("00000002-0000-4000-8000-000000000002");

    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.FromHours(7)));
    private readonly CompositeParameterValueValidator _paramValidator = new(
    [
        new NumericParameterDataTypeValidator(),
        new TextParameterDataTypeValidator(),
        new BooleanParameterDataTypeValidator(),
        new EnumParameterDataTypeValidator()
    ]);

    [Fact]
    public async Task BatchExamineInternalMedicine_ShouldCompleteAllEightSubSpecialties_IndependentlyInOneTransaction()
    {
        var repo = new InMemoryClinicalStationRepository();
        var specialtyLookup = CreateSpecialtyLookup();
        var examCase = CreateExamCase(ExamCaseStatuses.InProgress, PatientGenders.Male);
        examCase.VitalSign = new VitalSign { Id = Guid.NewGuid(), ExamCaseId = examCase.Id, HeightCm = 170m, WeightKg = 65m };

        var batchItems = new List<InternalMedicineStationExamineItem>();
        foreach (var childId in NoiChildIds)
        {
            var station = CreateStation(examCase.Id, childId, allowExemption: false);
            examCase.Stations.Add(station);

            var param = new ClinicalParameterDef
            {
                Id = Guid.NewGuid(),
                TemplateVersionId = TemplateId,
                SpecialtyId = childId,
                ParamCode = $"FINDING_{childId.ToString("N")[..4]}",
                ParamName = "Khám lâm sàng",
                DataType = ClinicalParameterDataTypes.Text,
                IsRequired = true,
                ApplicableGender = ApplicableGenders.All,
                DisplayOrder = 1
            };
            repo.Parameters.Add(param);

            batchItems.Add(new InternalMedicineStationExamineItem(
                station.Id,
                StationStatuses.Completed,
                "Bình thường",
                1,
                [new ParameterObservationInput(param.Id, null, "Chưa ghi nhận bất thường", null, null)],
                station.RowVersion));
        }
        examCase.BillingStatus = CaseBillingStatuses.Paid;
        repo.Cases.Add(examCase);

        var handler = new BatchExamineInternalMedicineCommandHandler(
            repo,
            _paramValidator,
            new FakeAuthorizer(BsNoiPracId, BsNoiUserId, NoiChildIds.ToHashSet()),
            specialtyLookup,
            new CaseReadinessEvaluator(new FakeDiagGateway(), specialtyLookup),
            new RecordingAuditLogWriter(),
            new FakeCurrentUser(BsNoiUserId, [KskRoles.SpecialtyDoctor]),
            _clock);

        var result = await handler.Handle(
            new BatchExamineInternalMedicineCommand(examCase.Id, batchItems),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(8, result.Value.Count);
        Assert.All(result.Value, s =>
        {
            Assert.Equal(StationStatuses.Completed, s.Status);
            Assert.Equal(BsNoiPracId, s.PractitionerId);
            Assert.Equal((short)1, s.SpecialtyClassification);
            Assert.Single(s.Parameters);
        });
        Assert.Equal(ExamCaseStatuses.ReadyForConclusion, examCase.Status);
    }

    [Fact]
    public async Task ExamineStation_ShouldBlock_WhenDoctorUnassignedOrLicenseExpired()
    {
        var repo = new InMemoryClinicalStationRepository();
        var examCase = CreateExamCase(ExamCaseStatuses.InProgress, PatientGenders.Female);
        var sanStation = CreateStation(examCase.Id, SanPkId, allowExemption: true);
        examCase.Stations.Add(sanStation);
        repo.Cases.Add(examCase);

        var specialtyLookup = CreateSpecialtyLookup();
        var evaluator = new CaseReadinessEvaluator(new FakeDiagGateway(), specialtyLookup);

        var unassignedHandler = new ExamineStationCommandHandler(
            repo,
            _paramValidator,
            new FakeAuthorizer(BsNoiPracId, BsNoiUserId, NoiChildIds.ToHashSet()),
            specialtyLookup,
            evaluator,
            new RecordingAuditLogWriter(),
            new FakeCurrentUser(BsNoiUserId, [KskRoles.SpecialtyDoctor]),
            _clock);

        var unassignedResult = await unassignedHandler.Handle(
            new ExamineStationCommand(examCase.Id, sanStation.Id, StationStatuses.InProgress, null, null, [], 1),
            CancellationToken.None);

        Assert.True(unassignedResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, unassignedResult.Error.Type);
        Assert.Equal("Iam.SpecialtyNotAuthorized", unassignedResult.Error.Code);

        var expiredHandler = new ExamineStationCommandHandler(
            repo,
            _paramValidator,
            new FakeAuthorizer(BsNoiPracId, BsNoiUserId, new HashSet<Guid> { SanPkId }, licenseExpired: true),
            specialtyLookup,
            evaluator,
            new RecordingAuditLogWriter(),
            new FakeCurrentUser(BsNoiUserId, [KskRoles.SpecialtyDoctor]),
            _clock);

        var expiredResult = await expiredHandler.Handle(
            new ExamineStationCommand(examCase.Id, sanStation.Id, StationStatuses.InProgress, null, null, [], 1),
            CancellationToken.None);

        Assert.True(expiredResult.IsFailure);
        Assert.Equal("Iam.LicenseExpired", expiredResult.Error.Code);
    }

    [Fact]
    public async Task ExemptStation_ShouldDeleteDraftObservations_SetExempted_AndWriteAudit()
    {
        var repo = new InMemoryClinicalStationRepository();
        var audit = new RecordingAuditLogWriter();
        var examCase = CreateExamCase(ExamCaseStatuses.InProgress, PatientGenders.Female);
        var sanStation = CreateStation(examCase.Id, SanPkId, allowExemption: true);
        var draftObs = new ClinicalObservation
        {
            Id = Guid.NewGuid(),
            StationExecutionId = sanStation.Id,
            ParameterDefId = Guid.NewGuid(),
            ValueText = "Nháp cũ"
        };
        sanStation.Observations.Add(draftObs);
        examCase.Stations.Add(sanStation);
        repo.Cases.Add(examCase);

        var specialtyLookup = CreateSpecialtyLookup();
        var handler = new ExemptStationCommandHandler(
            repo,
            new FakeAuthorizer(Guid.NewGuid(), BsNoiUserId, new HashSet<Guid> { SanPkId }),
            specialtyLookup,
            new CaseReadinessEvaluator(new FakeDiagGateway(), specialtyLookup),
            audit,
            new FakeCurrentUser(BsNoiUserId, [KskRoles.SpecialtyDoctor]),
            _clock);

        var result = await handler.Handle(
            new ExemptStationCommand(examCase.Id, sanStation.Id, "Bệnh nhân xác nhận xin miễn khám phụ khoa", RowVersion: 1),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(StationStatuses.Exempted, sanStation.Status);
        Assert.Null(sanStation.SpecialtyClassification);
        Assert.Empty(sanStation.Observations);
        Assert.Contains(repo.RemovedObservations, o => o.Id == draftObs.Id);
        Assert.Contains(audit.Entries, a => a.Action == "EXEMPT_STATION" && a.EntityId == sanStation.Id);
    }

    [Fact]
    public async Task ReopenStation_ShouldRollbackCaseFromReadyForConclusionToInProgress_AndWriteAudit()
    {
        var repo = new InMemoryClinicalStationRepository();
        var audit = new RecordingAuditLogWriter();
        var examCase = CreateExamCase(ExamCaseStatuses.ReadyForConclusion, PatientGenders.Male);
        var station = CreateStation(examCase.Id, NoiChildIds[0], allowExemption: false);
        station.Status = StationStatuses.Completed;
        station.PractitionerId = BsNoiPracId;
        station.CompletedAt = _clock.UtcNow;
        station.SpecialtyClassification = 1;
        station.SpecialtyConclusion = "Bình thường";
        examCase.Stations.Add(station);
        repo.Cases.Add(examCase);

        var handler = new ReopenStationCommandHandler(
            repo,
            new FakeAuthorizer(BsNoiPracId, BsNoiUserId, NoiChildIds.ToHashSet()),
            CreateSpecialtyLookup(),
            new FakePractitionerLookup(),
            audit,
            new FakeCurrentUser(BsNoiUserId, [KskRoles.SpecialtyDoctor]),
            _clock);

        var result = await handler.Handle(
            new ReopenStationCommand(examCase.Id, station.Id, "Cần kiểm tra lại tiếng tim sau khi có kết quả ECG", RowVersion: 1),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(StationStatuses.InProgress, station.Status);
        Assert.Null(station.CompletedAt);
        Assert.Equal(ExamCaseStatuses.InProgress, examCase.Status);
        Assert.Contains(audit.Entries, a => a.Action == "REOPEN_STATION" && a.EntityId == station.Id);
    }

    private static ExamCase CreateExamCase(string status, string gender) =>
        new()
        {
            Id = Guid.NewGuid(),
            CaseCode = "0003/GKSK-2026",
            TemplateVersionId = TemplateId,
            TemplateVersion = new ExamTemplateVersion { Id = TemplateId, FormCode = "TT25_PL24_MAU03_ADULT" },
            PurposeType = ExamPurposeTypes.Periodic,
            RequiresVitals = true,
            Status = status,
            Patient = new Patient
            {
                Id = Guid.NewGuid(),
                FullName = "Lê Quốc Cường",
                CitizenId = "089088003344",
                Gender = gender,
                DateOfBirth = new DateOnly(1988, 2, 10)
            }
        };

    private static StationExecution CreateStation(Guid caseId, Guid specialtyId, bool allowExemption) =>
        new()
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseId,
            SpecialtyId = specialtyId,
            OrderSource = StationOrderSources.PackageMandatory,
            IsRequired = true,
            AllowExemption = allowExemption,
            Status = StationStatuses.Pending,
            RowVersion = 1
        };

    private static FakeSpecialtyLookup CreateSpecialtyLookup()
    {
        var map = new Dictionary<Guid, SpecialtyLookupDto>
        {
            [NoiParentId] = new(NoiParentId, null, "NOI", "Nội khoa (Nhóm cha)", false, 0m, true),
            [SanPkId] = new(SanPkId, null, "SAN_PK", "Sản phụ khoa", true, 80000m, true)
        };
        for (var i = 0; i < NoiChildIds.Length; i++)
        {
            map[NoiChildIds[i]] = new(NoiChildIds[i], NoiParentId, $"NOI_{i + 1}", $"Nội con {i + 1}", true, 50000m, true);
        }
        return new FakeSpecialtyLookup(map);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.DateTime);
    }

    private sealed class FakeCurrentUser(Guid userId, IReadOnlyList<string> roles) : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid? UserId => userId;
        public string? Username => "bs.noi01";
        public IReadOnlyList<string> Roles => roles;
        public string? IpAddress => "127.0.0.1";
        public string? TraceId => "exam-test";
        public bool IsInRole(string role) => roles.Contains(role);
    }

    private sealed class FakeAuthorizer(Guid pracId, Guid userId, IReadOnlySet<Guid> allowedLeafs, bool licenseExpired = false) : IPractitionerAuthorizer
    {
        private readonly AuthorizedPractitionerDto _dto = new(pracId, userId, "BS-001", "BS. Tuấn", "BS CKII", "001829/AG-GPHN", new DateOnly(2033, 6, 1), true);
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeActiveLicenseAsync(Guid userAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult(licenseExpired ? Result<AuthorizedPractitionerDto>.Failure(Error.Forbidden("Iam.LicenseExpired", "Hết hạn GPHN")) : Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeSpecialtyStationAsync(Guid userAccountId, Guid targetSpecialtyId, CancellationToken cancellationToken = default)
        {
            if (licenseExpired) return Task.FromResult(Result<AuthorizedPractitionerDto>.Failure(Error.Forbidden("Iam.LicenseExpired", "Hết hạn GPHN")));
            return allowedLeafs.Contains(targetSpecialtyId)
                ? Task.FromResult(Result.Success(_dto))
                : Task.FromResult(Result<AuthorizedPractitionerDto>.Failure(Error.Forbidden("Iam.SpecialtyNotAuthorized", "Không được phân công")));
        }
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeConclusionAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizePractitionerByIdAsync(Guid practitionerId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<IReadOnlySet<Guid>>> GetAuthorizedLeafSpecialtyIdsAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(allowedLeafs));
    }

    private sealed class FakeSpecialtyLookup(Dictionary<Guid, SpecialtyLookupDto> map) : ISpecialtyLookup
    {
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(map.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(ids.Distinct().Where(map.ContainsKey).ToDictionary(id => id, id => map[id]));
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(map.TryGetValue(id, out var s) && s.IsLeaf && s.IsActive);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>(map.Values.ToList());
    }

    private sealed class FakePractitionerLookup : IPractitionerLookup
    {
        public Task<PractitionerLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<PractitionerLookupDto?>(null);
        public Task<IReadOnlyDictionary<Guid, PractitionerLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyDictionary<Guid, PractitionerLookupDto>>(new Dictionary<Guid, PractitionerLookupDto>());
    }

    private sealed class FakeDiagGateway : IDiagnosticOrderGateway
    {
        public Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(CreateInitialDiagnosticOrdersRequest request, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>([]));
        public Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DiagnosticOrderSummaryDto>>([]);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>>(new Dictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>());
        public Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DiagnosticCaseReadinessSummaryDto(examCaseId, 0, 0, 0, 0, [], []));
        public Task CancelPendingOrdersByExamCaseAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryClinicalStationRepository : IClinicalStationRepository
    {
        public List<ExamCase> Cases { get; } = [];
        public List<ClinicalParameterDef> Parameters { get; } = [];
        public List<ClinicalObservation> RemovedObservations { get; } = [];
        public Task<IReadOnlyList<StationExecution>> ListQueueStationsAsync(IReadOnlyCollection<Guid>? authorizedSpecialtyIds, Guid? specialtyId, string? stationStatus, string? search, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<StationExecution>>([]);
        public Task<ExamCase?> GetCaseWithStationsAndObservationsAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult(Cases.FirstOrDefault(c => c.Id == examCaseId));
        public Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(Guid templateVersionId, IReadOnlyCollection<Guid> specialtyIds, string patientGender, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ClinicalParameterDef>>(Parameters.Where(p => p.TemplateVersionId == templateVersionId && specialtyIds.Contains(p.SpecialtyId)).ToList());
        public void AddObservation(ClinicalObservation observation) { }
        public void RemoveObservations(IEnumerable<ClinicalObservation> observations) => RemovedObservations.AddRange(observations);
        public void AddStation(StationExecution station) { }
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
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
