using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.UpsertVitalSigns;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Vitals;

public sealed class VitalSignsStationTests
{
    private static readonly Guid NurseUserId = Guid.Parse("00000001-0000-4000-8000-000000000004");
    private static readonly Guid NursePractitionerId = Guid.Parse("00000002-0000-4000-8000-000000000001");

    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 20, 8, 0, 0, TimeSpan.FromHours(7)));
    private readonly FakeCurrentUser _currentUser = new(NurseUserId, [KskRoles.Nurse]);
    private readonly FakePractitionerAuthorizer _authorizer = new(NursePractitionerId, NurseUserId);
    private readonly InMemoryVitalSignsRepository _repository = new();
    private readonly FakeDiagnosticOrderGateway _diagGateway = new();
    private readonly RecordingAuditLogWriter _auditWriter = new();

    [Fact]
    public async Task UpsertVitalSigns_ShouldCalculateBmiToTwoDecimals_AndCreateRecord()
    {
        var examCase = CreateCase(ExamCaseStatuses.InProgress);
        _repository.Cases.Add(examCase);

        var handler = CreateHandler();
        var result = await handler.Handle(
            new UpsertVitalSignsCommand(
                examCase.Id,
                HeightCm: 170.0m,
                WeightKg: 78.5m,
                PulseRate: 84,
                SystolicBp: 145,
                DiastolicBp: 92,
                RespiratoryRate: 18,
                TemperatureC: 36.7m,
                PhysicalClassification: 3),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(27.16m, result.Value.Bmi);
        Assert.Equal(1, result.Value.RowVersion);
        Assert.Equal(NursePractitionerId, result.Value.RecordedBy);
        Assert.NotNull(examCase.VitalSign);
    }

    [Fact]
    public async Task UpsertVitalSigns_ShouldRejectConcludedLockedCase()
    {
        var examCase = CreateCase(ExamCaseStatuses.ConcludedLocked);
        _repository.Cases.Add(examCase);

        var result = await CreateHandler().Handle(
            new UpsertVitalSignsCommand(examCase.Id, 165m, 60m, 72, 120, 80, 16, 36.6m, 1),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, result.Error.Type);
        Assert.Equal("VitalSigns.InvalidCaseStatus", result.Error.Code);
    }

    [Fact]
    public async Task UpsertVitalSigns_ShouldReturnConflict_OnStaleRowVersion_AndWriteAuditOnSuccess()
    {
        var examCase = CreateCase(ExamCaseStatuses.InProgress);
        examCase.VitalSign = new VitalSign
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            HeightCm = 170m,
            WeightKg = 65m,
            Bmi = 22.49m,
            RecordedBy = NursePractitionerId,
            RecordedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow,
            RowVersion = 2
        };
        _repository.Cases.Add(examCase);

        var handler = CreateHandler();
        var staleResult = await handler.Handle(
            new UpsertVitalSignsCommand(examCase.Id, 170m, 70m, 75, 120, 80, 16, 36.6m, 1, RowVersion: 1),
            CancellationToken.None);

        Assert.True(staleResult.IsFailure);
        Assert.Equal(ErrorType.Conflict, staleResult.Error.Type);
        Assert.Equal("VitalSigns.ConcurrencyConflict", staleResult.Error.Code);

        var okResult = await handler.Handle(
            new UpsertVitalSignsCommand(examCase.Id, 170m, 70m, 75, 120, 80, 16, 36.6m, 1, RowVersion: 2),
            CancellationToken.None);

        Assert.True(okResult.IsSuccess);
        Assert.Equal(3, okResult.Value.RowVersion);
        Assert.Equal(24.22m, okResult.Value.Bmi);
        Assert.Contains(_auditWriter.Entries, a => a.Action == "UPDATE_VITAL_SIGNS" && a.EntityId == examCase.VitalSign.Id);
    }

    [Fact]
    public async Task UpsertVitalSigns_InAmendedCase_ShouldKeepAmendedStatus_SetDirtyFlag_AndWriteAudit()
    {
        var examCase = CreateCase(ExamCaseStatuses.Amended);
        examCase.VitalSign = new VitalSign
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCase.Id,
            HeightCm = 168m,
            WeightKg = 60m,
            RecordedBy = NursePractitionerId,
            RecordedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow,
            RowVersion = 1
        };
        _repository.Cases.Add(examCase);

        var result = await CreateHandler().Handle(
            new UpsertVitalSignsCommand(examCase.Id, 168m, 62m, 78, 122, 80, 16, 36.6m, 1, RowVersion: 1, Reason: "Cập nhật cân nặng đính chính"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ExamCaseStatuses.Amended, examCase.Status);
        Assert.True(examCase.AmendmentHasChanges);
        Assert.Contains(_auditWriter.Entries, a => a.Action == "AMEND_VITAL_SIGNS");
    }

    [Fact]
    public void ValidateMetrics_ShouldRejectInvalidBloodPressureLogic()
    {
        var result = VitalSign.ValidateMetrics(170m, 65m, 72, systolicBp: 80, diastolicBp: 90, 16, 36.6m, 1, null);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, result.Error.Type);
        Assert.Equal("VitalSigns.InvalidBloodPressureLogic", result.Error.Code);
    }

    private UpsertVitalSignsCommandHandler CreateHandler() =>
        new(_repository, new CaseReadinessEvaluator(_diagGateway, new EmptySpecialtyLookup()), _authorizer, _auditWriter, _currentUser, _clock);

    private static ExamCase CreateCase(string status) =>
        new()
        {
            Id = Guid.NewGuid(),
            CaseCode = "0001/GKSK-2026",
            Status = status,
            RequiresVitals = true,
            Patient = new Patient
            {
                Id = Guid.NewGuid(),
                FullName = "Nguyễn Văn Test",
                CitizenId = "089203001122",
                Gender = PatientGenders.Male,
                DateOfBirth = new DateOnly(2000, 1, 1)
            }
        };

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.DateTime);
    }

    private sealed class FakeCurrentUser(Guid userId, IReadOnlyList<string> roles) : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid? UserId => userId;
        public string? Username => "dieuduong01";
        public IReadOnlyList<string> Roles => roles;
        public string? IpAddress => "127.0.0.1";
        public string? TraceId => "vitals-test";
        public bool IsInRole(string role) => roles.Contains(role);
    }

    private sealed class FakePractitionerAuthorizer(Guid pracId, Guid userId) : IPractitionerAuthorizer
    {
        private readonly AuthorizedPractitionerDto _dto = new(pracId, userId, "DD-001", "ĐD. Lan", "Điều dưỡng", "004512/AG-CCHN", new DateOnly(2032, 3, 15), false);
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeActiveLicenseAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeSpecialtyStationAsync(Guid userAccountId, Guid targetSpecialtyId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizeConclusionAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<AuthorizedPractitionerDto>> AuthorizePractitionerByIdAsync(Guid practitionerId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success(_dto));
        public Task<Result<IReadOnlySet<Guid>>> GetAuthorizedLeafSpecialtyIdsAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success<IReadOnlySet<Guid>>(new HashSet<Guid>()));
    }

    private sealed class InMemoryVitalSignsRepository : IVitalSignsRepository
    {
        public List<ExamCase> Cases { get; } = [];
        public Task<IReadOnlyList<ExamCase>> ListQueueCasesAsync(bool? measuredOnly, bool? pendingOnly, string? search, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExamCase>>(Cases);
        public Task<ExamCase?> GetCaseWithVitalsAndStationsAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult(Cases.FirstOrDefault(c => c.Id == examCaseId));
        public void AddVitalSign(VitalSign vitalSign) { }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeDiagnosticOrderGateway : IDiagnosticOrderGateway
    {
        public Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(CreateInitialDiagnosticOrdersRequest request, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>([]));
        public Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DiagnosticOrderSummaryDto>>([]);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>>(new Dictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>());
        public Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DiagnosticCaseReadinessSummaryDto(examCaseId, 0, 0, 0, 0, [], []));
        public Task CancelPendingOrdersByExamCaseAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class EmptySpecialtyLookup : ISpecialtyLookup
    {
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<SpecialtyLookupDto?>(null);
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(new Dictionary<Guid, SpecialtyLookupDto>());
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>([]);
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
