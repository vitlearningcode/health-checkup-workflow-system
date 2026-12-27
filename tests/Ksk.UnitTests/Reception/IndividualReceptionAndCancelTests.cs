using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.CancelExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.RegisterIndividualExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Reception;

public sealed class IndividualReceptionAndCancelTests
{
    private static readonly Guid ReceptionistUserId = Guid.Parse("00000001-0000-4000-8000-000000000002");
    private static readonly Guid TemplateId = Guid.Parse("00000005-0000-4000-8000-000000000001");
    private static readonly Guid PackageWorkBasicId = Guid.Parse("00000008-0000-4000-8000-000000000001");

    private static readonly Guid NgoaiId = Guid.Parse("00000003-0000-4000-8000-000000000010");
    private static readonly Guid SanPkId = Guid.Parse("00000003-0000-4000-8000-000000000011");
    private static readonly Guid MatId = Guid.Parse("00000003-0000-4000-8000-000000000012");
    private static readonly Guid DaLieuId = Guid.Parse("00000003-0000-4000-8000-000000000015");

    private static readonly Guid ClsGluId = Guid.Parse("00000007-0000-4000-8000-000000000002");
    private static readonly Guid ClsEcgId = Guid.Parse("00000007-0000-4000-8000-000000000010");

    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 16, 8, 30, 0, TimeSpan.FromHours(7)));
    private readonly FakeCurrentUser _currentUser = new(ReceptionistUserId, [KskRoles.Receptionist]);
    private readonly InMemoryPatientRepository _patientRepo = new();
    private readonly InMemoryExamCaseRepository _caseRepo = new();
    private readonly InMemoryPackageRepository _packageRepo = new();
    private readonly InMemoryTemplateRepository _templateRepo = new();
    private readonly FakeSpecialtyLookup _specialtyLookup = new();
    private readonly FakeDiagnosticServiceLookup _diagLookup = new();
    private readonly FakeDiagnosticOrderGateway _diagOrderGateway = new();
    private readonly RecordingAuditLogWriter _auditWriter = new();

    public IndividualReceptionAndCancelTests()
    {
        var activeTemplate = new ExamTemplateVersion
        {
            Id = TemplateId,
            FormCode = "TT25_PL24_MAU03_ADULT",
            VersionNo = 1,
            Title = "Giấy khám sức khỏe Mẫu 03",
            LegalBasis = "TT 25/2026/TT-BYT",
            MinAgeYears = 18,
            ConclusionMode = ConclusionModes.Classification1To5,
            EffectiveFrom = new DateOnly(2026, 7, 1),
            Status = TemplateStatuses.Active
        };
        _templateRepo.Add(activeTemplate);

        var package = new ServicePackage
        {
            Id = PackageWorkBasicId,
            PackageCode = "PKG_WORK_BASIC",
            PackageName = "Gói KSK Đi làm chuẩn",
            TemplateVersionId = TemplateId,
            TemplateVersion = activeTemplate,
            PurposeType = ExamPurposeTypes.StudyOrWork,
            ApplicableGender = ApplicableGenders.All,
            BasePrice = 350000m,
            IsActive = true,
            Items =
            [
                new ServicePackageItem
                {
                    Id = Guid.NewGuid(),
                    ServicePackageId = PackageWorkBasicId,
                    ItemType = ServicePackageItemTypes.ClinicalSpecialty,
                    SpecialtyId = NgoaiId,
                    IsRequired = true,
                    AllowExemption = false,
                    ApplicableGender = ApplicableGenders.All,
                    ItemPriceSnapshot = 60000m
                },
                new ServicePackageItem
                {
                    Id = Guid.NewGuid(),
                    ServicePackageId = PackageWorkBasicId,
                    ItemType = ServicePackageItemTypes.ClinicalSpecialty,
                    SpecialtyId = SanPkId,
                    IsRequired = true,
                    AllowExemption = true,
                    ApplicableGender = ApplicableGenders.Female,
                    ItemPriceSnapshot = 80000m
                },
                new ServicePackageItem
                {
                    Id = Guid.NewGuid(),
                    ServicePackageId = PackageWorkBasicId,
                    ItemType = ServicePackageItemTypes.DiagnosticService,
                    DiagnosticServiceId = ClsGluId,
                    IsRequired = true,
                    AllowExemption = false,
                    ApplicableGender = ApplicableGenders.All,
                    ItemPriceSnapshot = 45000m
                }
            ]
        };
        _packageRepo.Add(package);
    }

    [Fact]
    public async Task RegisterIndividual_PackageWithExtraItems_ShouldFilterSanPkForMale_FreezeSnapshots_AndComputeTotal()
    {
        var malePatient = CreatePatient("089203001122", new DateOnly(2000, 4, 18), PatientGenders.Male);
        _patientRepo.Add(malePatient);

        var handler = CreateRegisterHandler();
        var result = await handler.Handle(
            new RegisterIndividualExamCaseCommand(
                PatientId: malePatient.Id,
                PurposeType: ExamPurposeTypes.StudyOrWork,
                ServicePackageId: PackageWorkBasicId,
                ExtraSpecialtyIds: [MatId],
                ExtraDiagnosticServiceIds: [ClsEcgId],
                RequiresVitals: true,
                SubjectCategory: "Người xin việc làm",
                PaymentSource: null,
                ExamReason: "Khám tuyển dụng",
                GuardianSnapshot: null,
                PortraitImageUrl: null,
                MedicalHistory: null,
                ConsentAccepted: true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = result.Value;
        Assert.Equal("0001/GKSK-2026", dto.CaseCode);
        Assert.Equal(ExamModes.Individual, dto.ExamMode);
        Assert.Equal(CaseBillingStatuses.Unpaid, dto.BillingStatus);
        Assert.Equal(ExamCaseStatuses.Registered, dto.Status);
        Assert.Equal(350000m, dto.PackagePriceSnapshot);
        Assert.Equal(60000m, dto.ExtraStationsAmount);
        Assert.Equal(120000m, dto.ExtraDiagnosticsAmount);
        Assert.Equal(530000m, dto.TotalAmount);

        // SAN_PK is excluded for MALE; NGOAI (package) + MAT (extra) remain
        Assert.Equal(2, dto.Stations.Count);
        Assert.DoesNotContain(dto.Stations, s => s.SpecialtyId == SanPkId);
        Assert.Equal(0m, Assert.Single(dto.Stations, s => s.SpecialtyId == NgoaiId).PriceSnapshot);
        Assert.Equal(StationOrderSources.OnDemandSelected, Assert.Single(dto.Stations, s => s.SpecialtyId == MatId).OrderSource);

        // Snapshots frozen
        Assert.Contains("089203001122", dto.PatientSnapshotJson);
        Assert.Contains("q01_illness_or_injury_5y", dto.MedicalHistoryJson);
        Assert.NotNull(dto.HistoryDeclaredAt);
        Assert.Single(_auditWriter.Entries);
    }

    [Fact]
    public async Task RegisterIndividual_OnDemand_ShouldSetZeroPackagePrice_AndSpawnSelectedServices()
    {
        var femalePatient = CreatePatient("089199004455", new DateOnly(1999, 7, 9), PatientGenders.Female);
        _patientRepo.Add(femalePatient);

        var handler = CreateRegisterHandler();
        var result = await handler.Handle(
            new RegisterIndividualExamCaseCommand(
                PatientId: femalePatient.Id,
                PurposeType: ExamPurposeTypes.OnDemand,
                ServicePackageId: null,
                ExtraSpecialtyIds: [MatId, DaLieuId],
                ExtraDiagnosticServiceIds: [ClsGluId],
                RequiresVitals: false,
                SubjectCategory: "Khám theo yêu cầu",
                PaymentSource: "Tự chi trả",
                ExamReason: "Kiểm tra mắt, da liễu và đường huyết",
                GuardianSnapshot: null,
                PortraitImageUrl: null,
                MedicalHistory: null,
                ConsentAccepted: true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.ServicePackageId);
        Assert.Equal(0m, result.Value.PackagePriceSnapshot);
        Assert.False(result.Value.RequiresVitals);
        Assert.Equal(120000m, result.Value.ExtraStationsAmount);
        Assert.Equal(45000m, result.Value.ExtraDiagnosticsAmount);
        Assert.Equal(165000m, result.Value.TotalAmount);
    }

    [Fact]
    public async Task CreatePatientValidator_ShouldRejectInvalid12DigitCccd_AndRegisterShouldRejectUnder18()
    {
        var validator = new CreatePatientCommandValidator(_clock);
        var badCccdResult = await validator.ValidateAsync(new CreatePatientCommand(
            CitizenIdTypes.Cccd,
            "VN",
            "089123",
            null,
            null,
            "Nguyễn Văn Thiếu",
            new DateOnly(2000, 1, 1),
            PatientGenders.Male,
            "Kinh",
            "O+",
            "0912345678",
            "Tỉnh An Giang",
            "Phường Mỹ Bình",
            null,
            null,
            null,
            null));

        Assert.False(badCccdResult.IsValid);
        Assert.Contains(badCccdResult.Errors, e => e.PropertyName == nameof(CreatePatientCommand.CitizenId));

        var underage = CreatePatient("089210001122", new DateOnly(2010, 5, 1), PatientGenders.Male);
        _patientRepo.Add(underage);

        var registerResult = await CreateRegisterHandler().Handle(
            new RegisterIndividualExamCaseCommand(
                underage.Id,
                ExamPurposeTypes.StudyOrWork,
                PackageWorkBasicId,
                null,
                null,
                true,
                null,
                null,
                null,
                null,
                null,
                null,
                true),
            CancellationToken.None);

        Assert.True(registerResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, registerResult.Error.Type);
        Assert.Equal("ExamCase.PatientUnderAge", registerResult.Error.Code);
    }

    [Fact]
    public async Task CancelExamCase_ShouldTransitionToCancelled_CancelPendingDiagnostics_AndWriteAudit()
    {
        var patient = CreatePatient("089203001122", new DateOnly(2000, 4, 18), PatientGenders.Male);
        _patientRepo.Add(patient);

        var register = await CreateRegisterHandler().Handle(
            new RegisterIndividualExamCaseCommand(
                patient.Id, ExamPurposeTypes.StudyOrWork, PackageWorkBasicId,
                null, null, true, null, null, null, null, null, null, true),
            CancellationToken.None);

        var cancelHandler = new CancelExamCaseCommandHandler(
            _caseRepo, _specialtyLookup, _diagOrderGateway, _auditWriter);

        var cancelResult = await cancelHandler.Handle(
            new CancelExamCaseCommand(register.Value.Id, "Bệnh nhân hoãn lịch khám sang tuần sau"),
            CancellationToken.None);

        Assert.True(cancelResult.IsSuccess);
        Assert.Equal(ExamCaseStatuses.Cancelled, cancelResult.Value.Status);
        Assert.All(cancelResult.Value.DiagnosticOrders, o => Assert.Equal("CANCELLED", o.Status));
        Assert.Contains(_auditWriter.Entries, a => a.Action == "CANCEL_CASE" && a.EntityId == register.Value.Id);
    }

    private RegisterIndividualExamCaseCommandHandler CreateRegisterHandler() =>
        new(
            _patientRepo,
            _caseRepo,
            _packageRepo,
            _templateRepo,
            _specialtyLookup,
            _diagLookup,
            _diagOrderGateway,
            _auditWriter,
            _currentUser,
            _clock);

    private Patient CreatePatient(string cccd, DateOnly dob, string gender) =>
        new()
        {
            Id = Guid.NewGuid(),
            CitizenIdType = CitizenIdTypes.Cccd,
            NationalityCode = "VN",
            CitizenId = cccd,
            FullName = "Nguyễn Văn Test",
            DateOfBirth = dob,
            Gender = gender,
            CurrentProvince = "Tỉnh An Giang",
            CurrentWard = "Phường Mỹ Bình",
            CreatedAt = _clock.UtcNow,
            UpdatedAt = _clock.UtcNow
        };

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
    }

    private sealed class FakeCurrentUser(Guid userId, IReadOnlyList<string> roles) : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid? UserId => userId;
        public string? Username => "letan01";
        public IReadOnlyList<string> Roles => roles;
        public string? IpAddress => "127.0.0.1";
        public string? TraceId => "test-trace";
        public bool IsInRole(string role) => roles.Contains(role);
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

    private sealed class InMemoryPatientRepository : IPatientRepository
    {
        private readonly List<Patient> _items = [];
        public Task<IReadOnlyList<Patient>> SearchAsync(string? search, string? citizenId, string? fullName, string? phoneNumber, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Patient>>(_items);
        public Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(p => p.Id == id));
        public Task<Patient?> GetByIdentityAsync(string citizenIdType, string nationalityCode, string citizenId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(p => p.CitizenIdType == citizenIdType && p.NationalityCode == nationalityCode && p.CitizenId == citizenId));
        public Task<bool> ExistsByIdentityAsync(string citizenIdType, string nationalityCode, string citizenId, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.Any(p => p.CitizenIdType == citizenIdType && p.NationalityCode == nationalityCode && p.CitizenId == citizenId && (!excludeId.HasValue || p.Id != excludeId.Value)));
        public void Add(Patient patient) => _items.Add(patient);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryExamCaseRepository : IExamCaseRepository
    {
        public List<ExamCase> Items { get; } = [];
        public Task<IReadOnlyList<ExamCase>> ListAsync(ExamCaseListFilter filter, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ExamCase>>(Items);
        public Task<ExamCase?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(x => x.Id == id));
        public Task<bool> HasOpenCaseForPurposeAsync(Guid patientId, string purposeType, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(x => x.PatientId == patientId && x.PurposeType == purposeType && ExamCaseStatuses.OpenStatuses.Contains(x.Status)));
        public Task<bool> HasActiveCaseInContractAsync(Guid corporateContractId, Guid patientId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(x => x.CorporateContractId == corporateContractId && x.PatientId == patientId && x.Status != ExamCaseStatuses.Cancelled));
        public Task<IReadOnlySet<string>> GetActiveCitizenIdsInContractAsync(Guid corporateContractId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<string>>(Items.Where(x => x.CorporateContractId == corporateContractId && x.Status != ExamCaseStatuses.Cancelled).Select(x => x.Patient.CitizenId).ToHashSet());
        public Task<IReadOnlySet<Guid>> GetPatientIdsWithOpenCaseForPurposeAsync(IReadOnlyCollection<Guid> patientIds, string purposeType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
        public Task<IReadOnlyList<string>> GenerateNextCaseCodesAsync(int year, int count, CancellationToken cancellationToken = default)
        {
            var next = Items.Count;
            IReadOnlyList<string> codes = Enumerable.Range(1, count).Select(i => $"{next + i:D4}/GKSK-{year}").ToList();
            return Task.FromResult(codes);
        }
        public void Add(ExamCase examCase) => Items.Add(examCase);
        public void AddStations(IEnumerable<StationExecution> stations) { }
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPackageRepository : IServicePackageRepository
    {
        private readonly List<ServicePackage> _items = [];
        public Task<IReadOnlyList<ServicePackage>> ListWithDetailsAsync(string? purposeType, string? gender, bool? activeOnly, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ServicePackage>>(_items);
        public Task<ServicePackage?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(p => p.Id == id));
        public Task<bool> ExistsByCodeAsync(string packageCode, Guid? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<ServicePackageItem?> GetItemByIdAsync(Guid servicePackageId, Guid itemId, CancellationToken cancellationToken = default) => Task.FromResult<ServicePackageItem?>(null);
        public Task<bool> HasSpecialtyItemAsync(Guid servicePackageId, Guid specialtyId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> HasDiagnosticServiceItemAsync(Guid servicePackageId, Guid diagnosticServiceId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void Add(ServicePackage servicePackage) => _items.Add(servicePackage);
        public void AddItem(ServicePackageItem item) { }
        public void RemoveItem(ServicePackageItem item) { }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryTemplateRepository : IExamTemplateRepository
    {
        private readonly List<ExamTemplateVersion> _items = [];
        public Task<IReadOnlyList<(ExamTemplateVersion Template, int ParameterCount)>> ListWithParameterCountsAsync(string? formCode, string? status, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ExamTemplateVersion?> GetByIdWithParametersAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(t => t.Id == id));
        public Task<ExamTemplateVersion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(t => t.Id == id));
        public Task<bool> ExistsByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.Any(t => t.Id == id));
        public Task<bool> ExistsByFormCodeAndVersionAsync(string formCode, short versionNo, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<short> GetMaxVersionNoAsync(string formCode, CancellationToken cancellationToken = default) => Task.FromResult((short)1);
        public Task<ExamTemplateVersion?> GetActiveByFormCodeAsync(string formCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(t => t.FormCode == formCode && t.Status == TemplateStatuses.Active));
        public Task<ClinicalParameterDef?> GetParameterByIdAsync(Guid templateVersionId, Guid parameterId, CancellationToken cancellationToken = default) => Task.FromResult<ClinicalParameterDef?>(null);
        public Task<bool> ParamCodeExistsAsync(Guid templateVersionId, string paramCode, Guid? excludeParameterId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void Add(ExamTemplateVersion template) => _items.Add(template);
        public void AddParameter(ClinicalParameterDef parameter) { }
        public void RemoveParameter(ClinicalParameterDef parameter) { }
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeSpecialtyLookup : ISpecialtyLookup
    {
        private readonly Dictionary<Guid, SpecialtyLookupDto> _items = new()
        {
            [NgoaiId] = new SpecialtyLookupDto(NgoaiId, null, "NGOAI", "Ngoại khoa", true, 60000m, true),
            [SanPkId] = new SpecialtyLookupDto(SanPkId, null, "SAN_PK", "Sản phụ khoa", true, 80000m, true),
            [MatId] = new SpecialtyLookupDto(MatId, null, "MAT", "Mắt", true, 60000m, true),
            [DaLieuId] = new SpecialtyLookupDto(DaLieuId, null, "DA_LIEU", "Da liễu", true, 60000m, true)
        };
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(ids.Distinct().Where(_items.ContainsKey).ToDictionary(id => id, id => _items[id]));
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.TryGetValue(id, out var s) && s.IsLeaf && s.IsActive);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>(_items.Values.ToList());
    }

    private sealed class FakeDiagnosticServiceLookup : IDiagnosticServiceLookup
    {
        private readonly Dictionary<Guid, DiagnosticServiceLookupDto> _items = new()
        {
            [ClsGluId] = new DiagnosticServiceLookupDto(ClsGluId, "CLS_GLU", "Định lượng Glucose máu đói", "BIOCHEMISTRY", "NUMERIC", "mmol/L", 45000m, true),
            [ClsEcgId] = new DiagnosticServiceLookupDto(ClsEcgId, "CLS_ECG", "Điện tâm đồ thường quy", "IMAGING", "TEXT", null, 120000m, true)
        };
        public Task<DiagnosticServiceLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto>>(ids.Distinct().Where(_items.ContainsKey).ToDictionary(id => id, id => _items[id]));
        public Task<bool> ExistsActiveAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.TryGetValue(id, out var d) && d.IsActive);
    }

    private sealed class FakeDiagnosticOrderGateway : IDiagnosticOrderGateway
    {
        private readonly List<DiagnosticOrderSummaryDto> _orders = [];

        public Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(
            CreateInitialDiagnosticOrdersRequest request,
            CancellationToken cancellationToken = default)
        {
            var created = request.Items.Select(i =>
            {
                var price = i.OrderSource == "PACKAGE_MANDATORY" ? 0m : i.PriceSnapshotOverride ?? (i.DiagnosticServiceId == ClsEcgId ? 120000m : 45000m);
                var dto = new DiagnosticOrderSummaryDto(
                    Guid.NewGuid(), request.ExamCaseId, null, i.DiagnosticServiceId,
                    i.DiagnosticServiceId == ClsEcgId ? "CLS_ECG" : "CLS_GLU",
                    "BIOCHEMISTRY",
                    i.DiagnosticServiceId == ClsEcgId ? "Điện tâm đồ" : "Glucose máu đói",
                    price, "mmol/L", "3.9 - 6.4 mmol/L", i.OrderSource, i.IsRequired, "ORDERED",
                    null, null, null, "NORMAL", null, request.OrderedByUserId, DateTimeOffset.UtcNow, null, null);
                _orders.Add(dto);
                return dto;
            }).ToList();

            return Task.FromResult(Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>(created));
        }

        public Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DiagnosticOrderSummaryDto>>(_orders.Where(o => o.ExamCaseId == examCaseId).ToList());

        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>>(
                _orders.Where(o => examCaseIds.Contains(o.ExamCaseId)).GroupBy(o => o.ExamCaseId).ToDictionary(g => g.Key, g => (IReadOnlyList<DiagnosticOrderSummaryDto>)g.ToList()));

        public Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(Guid examCaseId, CancellationToken cancellationToken = default)
        {
            var active = _orders.Where(o => o.ExamCaseId == examCaseId && o.Status != "CANCELLED").ToList();
            var req = active.Where(o => o.IsRequired).ToList();
            var pending = req.Where(o => o.Status != "RESULTED")
                .Select(o => new PendingRequiredDiagnosticDto(o.Id, o.DiagnosticServiceId, o.ServiceCode, o.ServiceNameSnapshot, o.Status))
                .ToList();
            var abnormal = active.Where(o => o.Status == "RESULTED" && o.AbnormalFlag != "NORMAL")
                .Select(o => new AbnormalDiagnosticOrderDto(o.Id, o.DiagnosticServiceId, o.ServiceCode, o.Category, o.ServiceNameSnapshot, o.ResultNumeric, o.ResultText, o.UnitSnapshot, o.RefRangeSnapshot, o.AbnormalFlag))
                .ToList();
            return Task.FromResult(new DiagnosticCaseReadinessSummaryDto(examCaseId, active.Count, req.Count, req.Count - pending.Count, pending.Count, pending, abnormal));
        }

        public Task CancelPendingOrdersByExamCaseAsync(Guid examCaseId, CancellationToken cancellationToken = default)
        {
            for (var i = 0; i < _orders.Count; i++)
            {
                if (_orders[i].ExamCaseId == examCaseId && _orders[i].Status == "ORDERED")
                {
                    _orders[i] = _orders[i] with { Status = "CANCELLED" };
                }
            }

            return Task.CompletedTask;
        }
    }
}
