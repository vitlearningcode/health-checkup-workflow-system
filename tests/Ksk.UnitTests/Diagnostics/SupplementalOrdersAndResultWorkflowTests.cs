using Ksk.Modules.Diagnostics.Application.Orders.AddSupplementalOrder;
using Ksk.Modules.Diagnostics.Application.Orders.CancelOrder;
using Ksk.Modules.Diagnostics.Application.Orders.EnterResult;
using Ksk.Modules.Diagnostics.Domain;
using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.AddSupplementalStation;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Diagnostics;

public sealed class SupplementalOrdersAndResultWorkflowTests
{
    private static readonly Guid DoctorUserId = Guid.Parse("00000001-0000-4000-8000-000000000005");
    private static readonly Guid DoctorPracId = Guid.Parse("00000002-0000-4000-8000-000000000002");
    private static readonly Guid LabTechUserId = Guid.Parse("00000001-0000-4000-8000-000000000009");
    private static readonly Guid LabTechPracId = Guid.Parse("00000002-0000-4000-8000-000000000006");

    private static readonly Guid DaLieuId = Guid.Parse("00000003-0000-4000-8000-000000000015");
    private static readonly Guid ClsAstId = Guid.Parse("00000007-0000-4000-8000-000000000005");
    private static readonly Guid ClsCbcId = Guid.Parse("00000007-0000-4000-8000-000000000001");

    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.FromHours(7)));

    [Fact]
    public async Task AddSupplementalStation_ShouldSnapshotDefaultPrice_AndRollbackReadyToInProgress()
    {
        var examCase = new ExamCase
        {
            Id = Guid.NewGuid(),
            CaseCode = "0004/GKSK-2026",
            Status = ExamCaseStatuses.ReadyForConclusion,
            BillingStatus = CaseBillingStatuses.Paid,
            Patient = new Patient { Id = Guid.NewGuid(), Gender = PatientGenders.Female, FullName = "Trâm", CitizenId = "089199004455" }
        };
        var repo = new InMemoryStationRepo(examCase);
        var audit = new RecordingAuditLogWriter();

        var handler = new AddSupplementalStationCommandHandler(
            repo,
            new FakeSpecialtyLookup(),
            new FakeAuthorizer(DoctorPracId, DoctorUserId),
            audit,
            new FakeCurrentUser(DoctorUserId, [KskRoles.SpecialtyDoctor]),
            _clock);

        var result = await handler.Handle(
            new AddSupplementalStationCommand(examCase.Id, DaLieuId, IsRequired: true, Reason: "Cần khám thêm Da liễu"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(StationOrderSources.DoctorSupplemental, result.Value.OrderSource);
        Assert.Equal(60000m, result.Value.PriceSnapshot);
        Assert.Equal(ExamCaseStatuses.InProgress, examCase.Status);
        Assert.Equal(CaseBillingStatuses.Paid, examCase.BillingStatus);
        Assert.Contains(audit.Entries, a => a.Action == "ADD_SUPPLEMENTAL_SERVICE");
    }

    [Fact]
    public async Task AddSupplementalDiagnosticOrder_AndEnterNumericResult_ShouldFlagByGender()
    {
        var caseId = Guid.NewGuid();
        var femaleSnapshot = new ExamCaseClinicalSnapshotDto(
            caseId, "0004/GKSK-2026", Guid.NewGuid(), "Phạm Ngọc Bích Trâm", "089199004455",
            new DateOnly(1999, 7, 9), "FEMALE", null, "INDIVIDUAL", "STUDY_OR_WORK", "READY_FOR_CONCLUSION", false, _clock.UtcNow);

        var astService = new DiagnosticService
        {
            Id = ClsAstId,
            ServiceCode = "CLS_AST",
            ServiceName = "Định lượng hoạt độ AST (GOT)",
            Category = DiagnosticCategories.Biochemistry,
            ResultDataType = DiagnosticResultDataTypes.Numeric,
            Unit = "U/L",
            RefMinMale = 0m,
            RefMaxMale = 40m,
            RefMinFemale = 0m,
            RefMaxFemale = 32m,
            DefaultPrice = 50000m,
            IsActive = true
        };

        var orderRepo = new InMemoryDiagnosticOrderRepository([astService]);
        var serviceRepo = new InMemoryDiagnosticServiceRepository([astService]);
        var clinicalGateway = new FakeClinicalGateway(femaleSnapshot);
        var audit = new RecordingAuditLogWriter();

        var addHandler = new AddSupplementalDiagnosticOrderCommandHandler(
            orderRepo, serviceRepo, clinicalGateway, new FakeAuthorizer(DoctorPracId, DoctorUserId), audit,
            new FakeCurrentUser(DoctorUserId, [KskRoles.SpecialtyDoctor]), _clock);

        var addResult = await addHandler.Handle(
            new AddSupplementalDiagnosticOrderCommand(caseId, ClsAstId, IsRequired: true),
            CancellationToken.None);

        Assert.True(addResult.IsSuccess);
        Assert.Equal(DiagnosticOrderSources.DoctorSupplemental, addResult.Value.OrderSource);
        Assert.Equal(50000m, addResult.Value.PriceSnapshot);
        Assert.Equal("0 - 32 U/L", addResult.Value.RefRangeSnapshot);
        Assert.Equal("IN_PROGRESS", clinicalGateway.CurrentStatus);

        var enterHandler = new EnterDiagnosticOrderResultCommandHandler(
            orderRepo, clinicalGateway, new FakeAuthorizer(LabTechPracId, LabTechUserId), audit,
            new FakeCurrentUser(LabTechUserId, [KskRoles.LabTech]), _clock);

        // 36 U/L is normal for MALE (0-40) but HIGH for FEMALE (0-32)
        var resultEntry = await enterHandler.Handle(
            new EnterDiagnosticOrderResultCommand(
                addResult.Value.OrderId,
                ResultNumeric: 36m,
                ResultText: null,
                ResultDetailsJson: null,
                AbnormalFlag: null,
                AttachmentUrl: null,
                RowVersion: 1),
            CancellationToken.None);

        Assert.True(resultEntry.IsSuccess);
        Assert.Equal(DiagnosticOrderStatuses.Resulted, resultEntry.Value.Status);
        Assert.Equal(DiagnosticAbnormalFlags.High, resultEntry.Value.AbnormalFlag);
        Assert.Equal(2, resultEntry.Value.RowVersion);
    }

    [Fact]
    public async Task EnterDiagnosticOrderResult_PanelJson_ShouldAutoDetectAbnormalItem_AndCancelShouldBlockResulted()
    {
        var caseId = Guid.NewGuid();
        var snapshot = new ExamCaseClinicalSnapshotDto(
            caseId, "0003/GKSK-2026", Guid.NewGuid(), "Lê Quốc Cường", "089088003344",
            new DateOnly(1988, 2, 10), "MALE", null, "CORPORATE_BATCH", "PERIODIC", "IN_PROGRESS", false, _clock.UtcNow);

        var cbcService = new DiagnosticService
        {
            Id = ClsCbcId,
            ServiceCode = "CLS_CBC",
            ServiceName = "Công thức máu",
            Category = DiagnosticCategories.Hematology,
            ResultDataType = DiagnosticResultDataTypes.PanelJson,
            DefaultPrice = 90000m,
            IsActive = true
        };

        var order = new DiagnosticOrder
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseId,
            DiagnosticServiceId = ClsCbcId,
            DiagnosticService = cbcService,
            ServiceNameSnapshot = cbcService.ServiceName,
            OrderSource = DiagnosticOrderSources.PackageMandatory,
            Status = DiagnosticOrderStatuses.Ordered,
            RowVersion = 1
        };

        var orderRepo = new InMemoryDiagnosticOrderRepository([cbcService]);
        orderRepo.Add(order);
        var clinicalGateway = new FakeClinicalGateway(snapshot);
        var audit = new RecordingAuditLogWriter();

        var enterHandler = new EnterDiagnosticOrderResultCommandHandler(
            orderRepo, clinicalGateway, new FakeAuthorizer(LabTechPracId, LabTechUserId), audit,
            new FakeCurrentUser(LabTechUserId, [KskRoles.LabTech]), _clock);

        var panelJson = """{"wbc":{"value":13.2,"unit":"G/L","ref":"4.0 - 10.0","flag":"HIGH"},"rbc":{"value":4.8,"unit":"T/L","ref":"4.2 - 5.8","flag":"NORMAL"}}""";
        var resultEntry = await enterHandler.Handle(
            new EnterDiagnosticOrderResultCommand(order.Id, null, "Bạch cầu tăng nhẹ", panelJson, null, null, RowVersion: 1),
            CancellationToken.None);

        Assert.True(resultEntry.IsSuccess);
        Assert.Equal(DiagnosticAbnormalFlags.Abnormal, resultEntry.Value.AbnormalFlag);

        var cancelHandler = new CancelDiagnosticOrderCommandHandler(
            orderRepo, clinicalGateway, new FakeAuthorizer(LabTechPracId, LabTechUserId), audit,
            new FakeCurrentUser(LabTechUserId, [KskRoles.LabTech]), _clock);

        var cancelResult = await cancelHandler.Handle(
            new CancelDiagnosticOrderCommand(order.Id, "Hủy nhầm sau khi đã trả kết quả"),
            CancellationToken.None);

        Assert.True(cancelResult.IsFailure);
        Assert.Equal("Diagnostics.CannotCancelResultedOrder", cancelResult.Error.Code);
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
        public string? Username => "user";
        public IReadOnlyList<string> Roles => roles;
        public string? IpAddress => "127.0.0.1";
        public string? TraceId => "diag-test";
        public bool IsInRole(string role) => roles.Contains(role);
    }

    private sealed class FakeAuthorizer(Guid pracId, Guid userId) : IPractitionerAuthorizer
    {
        private readonly AuthorizedPractitionerDto _dto = new(pracId, userId, "CODE", "Name", "Title", "LIC", new DateOnly(2033, 1, 1), false);
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeActiveLicenseAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeSpecialtyStationAsync(Guid userAccountId, Guid targetSpecialtyId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeConclusionAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizePractitionerByIdAsync(Guid practitionerId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<IReadOnlySet<Guid>>> GetAuthorizedLeafSpecialtyIdsAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success<IReadOnlySet<Guid>>(new HashSet<Guid>()));
    }

    private sealed class FakeSpecialtyLookup : ISpecialtyLookup
    {
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<SpecialtyLookupDto?>(id == DaLieuId ? new(DaLieuId, null, "DA_LIEU", "Da liễu", true, 60000m, true) : null);
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(new Dictionary<Guid, SpecialtyLookupDto>());
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == DaLieuId);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>([]);
    }

    private sealed class InMemoryStationRepo(ExamCase examCase) : IClinicalStationRepository
    {
        public Task<IReadOnlyList<StationExecution>> ListQueueStationsAsync(IReadOnlyCollection<Guid>? authorizedSpecialtyIds, Guid? specialtyId, string? stationStatus, string? search, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<StationExecution>>([]);
        public Task<ExamCase?> GetCaseWithStationsAndObservationsAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult(examCase.Id == examCaseId ? examCase : null);
        public Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(Guid templateVersionId, IReadOnlyCollection<Guid> specialtyIds, string patientGender, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ClinicalParameterDef>>([]);
        public void AddObservation(ClinicalObservation observation) { }
        public void RemoveObservations(IEnumerable<ClinicalObservation> observations) { }
        public void AddStation(StationExecution station) { }
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryDiagnosticOrderRepository(IReadOnlyList<DiagnosticService>? services = null) : IDiagnosticOrderRepository
    {
        private readonly List<DiagnosticOrder> _orders = [];
        public Task<IReadOnlyList<DiagnosticOrder>> ListQueueAsync(IReadOnlyCollection<Guid> allowedExamCaseIds, string? category, string? status, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DiagnosticOrder>>(_orders.Where(o => allowedExamCaseIds.Contains(o.ExamCaseId)).ToList());
        public Task<DiagnosticOrder?> GetByIdWithServiceAsync(Guid orderId, CancellationToken cancellationToken = default)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            if (order is not null && order.DiagnosticService is null && services is not null)
            {
                order.DiagnosticService = services.FirstOrDefault(s => s.Id == order.DiagnosticServiceId);
            }

            return Task.FromResult(order);
        }
        public Task<bool> HasPendingOrderAsync(Guid examCaseId, Guid diagnosticServiceId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_orders.Any(o => o.ExamCaseId == examCaseId && o.DiagnosticServiceId == diagnosticServiceId && o.Status == DiagnosticOrderStatuses.Ordered));
        public void Add(DiagnosticOrder order) => _orders.Add(order);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryDiagnosticServiceRepository(List<DiagnosticService> services) : IDiagnosticServiceRepository
    {
        public Task<IReadOnlyList<DiagnosticService>> ListAsync(string? category, bool? activeOnly, string? search, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DiagnosticService>>(services);
        public Task<DiagnosticService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(services.FirstOrDefault(s => s.Id == id));
        public Task<bool> ExistsByServiceCodeAsync(string serviceCode, Guid? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void Add(DiagnosticService service) => services.Add(service);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeClinicalGateway(ExamCaseClinicalSnapshotDto snapshot) : IExamCaseClinicalGateway
    {
        public string CurrentStatus { get; private set; } = snapshot.Status;
        public Task<ExamCaseClinicalSnapshotDto?> GetCaseSnapshotAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<ExamCaseClinicalSnapshotDto?>(examCaseId == snapshot.ExamCaseId ? snapshot with { Status = CurrentStatus } : null);
        public Task<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>> GetCasesByIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>>(new Dictionary<Guid, ExamCaseClinicalSnapshotDto>());
        public Task<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>> GetActiveQueueCasesAsync(string? search, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, ExamCaseClinicalSnapshotDto>>(new Dictionary<Guid, ExamCaseClinicalSnapshotDto> { [snapshot.ExamCaseId] = snapshot with { Status = CurrentStatus } });
        public Task<Result<ExamCaseClinicalSnapshotDto>> ValidateCaseForClinicalActionAsync(Guid examCaseId, Guid? orderedFromStationId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success(snapshot with { Status = CurrentStatus }));
        public Task<Result> NotifySupplementalDiagnosticOrderedAsync(Guid examCaseId, bool isRequired, CancellationToken cancellationToken = default)
        {
            if (CurrentStatus == "READY_FOR_CONCLUSION" && isRequired) CurrentStatus = "IN_PROGRESS";
            return Task.FromResult(Result.Success());
        }
        public Task<Result> NotifyDiagnosticOrderUpdatedAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success());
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
