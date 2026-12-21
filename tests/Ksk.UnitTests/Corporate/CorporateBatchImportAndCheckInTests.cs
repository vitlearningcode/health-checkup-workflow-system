using ClosedXML.Excel;
using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.CancelBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.CommitBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ExportBatchErrorReport;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ValidateBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.CheckIn.CheckInCorporateCase;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.HealthCheck.Infrastructure.Excel;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Corporate;

public sealed class CorporateBatchImportAndCheckInTests
{
    private static readonly Guid ReceptionistUserId = Guid.Parse("00000001-0000-4000-8000-000000000002");
    private static readonly Guid ContractId = Guid.Parse("00000011-0000-4000-8000-000000000001");
    private static readonly Guid MalePkgId = Guid.Parse("00000008-0000-4000-8000-000000000002");
    private static readonly Guid FemalePkgId = Guid.Parse("00000008-0000-4000-8000-000000000003");
    private static readonly Guid NgoaiId = Guid.Parse("00000003-0000-4000-8000-000000000010");
    private static readonly Guid SanPkId = Guid.Parse("00000003-0000-4000-8000-000000000011");
    private static readonly Guid ClsGluId = Guid.Parse("00000007-0000-4000-8000-000000000002");

    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.FromHours(7)));
    private readonly FakeCurrentUser _currentUser = new(ReceptionistUserId, [KskRoles.Receptionist]);
    private readonly ClosedXmlCorporateBatchExcelService _excelService = new();
    private readonly InMemoryContractRepository _contractRepo = new();
    private readonly InMemoryBatchImportRepository _batchRepo = new();
    private readonly InMemoryPatientRepository _patientRepo = new();
    private readonly InMemoryExamCaseRepository _caseRepo = new();
    private readonly FakeSpecialtyLookup _specialtyLookup = new();
    private readonly FakeDiagnosticOrderGateway _diagGateway = new();
    private readonly FakeBillingGateway _billingGateway = new();
    private readonly RecordingAuditLogWriter _auditWriter = new();

    public CorporateBatchImportAndCheckInTests()
    {
        var template = new ExamTemplateVersion
        {
            Id = Guid.NewGuid(),
            FormCode = "TT25_PL24_MAU03_ADULT",
            VersionNo = 1,
            MinAgeYears = 18,
            ConclusionMode = ConclusionModes.Classification1To5,
            Status = TemplateStatuses.Active
        };

        var malePkg = new ServicePackage
        {
            Id = MalePkgId,
            PackageCode = "PKG_PER_BASIC_M",
            PackageName = "Gói KSK Định kỳ Cơ bản — Nam",
            TemplateVersionId = template.Id,
            TemplateVersion = template,
            PurposeType = ExamPurposeTypes.Periodic,
            ApplicableGender = ApplicableGenders.Male,
            BasePrice = 450000m,
            IsActive = true,
            Items =
            [
                new ServicePackageItem { Id = Guid.NewGuid(), ServicePackageId = MalePkgId, ItemType = ServicePackageItemTypes.ClinicalSpecialty, SpecialtyId = NgoaiId, ApplicableGender = ApplicableGenders.All },
                new ServicePackageItem { Id = Guid.NewGuid(), ServicePackageId = MalePkgId, ItemType = ServicePackageItemTypes.DiagnosticService, DiagnosticServiceId = ClsGluId, ApplicableGender = ApplicableGenders.All }
            ]
        };

        var femalePkg = new ServicePackage
        {
            Id = FemalePkgId,
            PackageCode = "PKG_PER_BASIC_F",
            PackageName = "Gói KSK Định kỳ Cơ bản — Nữ",
            TemplateVersionId = template.Id,
            TemplateVersion = template,
            PurposeType = ExamPurposeTypes.Periodic,
            ApplicableGender = ApplicableGenders.Female,
            BasePrice = 520000m,
            IsActive = true,
            Items =
            [
                new ServicePackageItem { Id = Guid.NewGuid(), ServicePackageId = FemalePkgId, ItemType = ServicePackageItemTypes.ClinicalSpecialty, SpecialtyId = NgoaiId, ApplicableGender = ApplicableGenders.All },
                new ServicePackageItem { Id = Guid.NewGuid(), ServicePackageId = FemalePkgId, ItemType = ServicePackageItemTypes.ClinicalSpecialty, SpecialtyId = SanPkId, AllowExemption = true, ApplicableGender = ApplicableGenders.Female },
                new ServicePackageItem { Id = Guid.NewGuid(), ServicePackageId = FemalePkgId, ItemType = ServicePackageItemTypes.DiagnosticService, DiagnosticServiceId = ClsGluId, ApplicableGender = ApplicableGenders.All }
            ]
        };

        _contractRepo.Add(new CorporateContract
        {
            Id = ContractId,
            ContractCode = "HD-KSK-2026-001",
            CompanyName = "Công ty TNHH Thủy sản Mỹ Quý",
            TaxCode = "1601234567",
            ContactPerson = "Nguyễn Thị Thu Hà",
            ContactPhone = "02963889900",
            DefaultPackageMaleId = MalePkgId,
            DefaultPackageFemaleId = FemalePkgId,
            DefaultPackageMale = malePkg,
            DefaultPackageFemale = femalePkg,
            ExpectedHeadcount = 50,
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 1, 31),
            Status = CorporateContractStatuses.Active
        });
    }

    [Fact]
    public async Task BatchImportPipeline_ShouldValidateSha256Idempotency_AllowCancelReupload_CommitGenderPackages_AndCheckIn()
    {
        var xlsxBytes = BuildTestWorkbook();

        var validateHandler = new ValidateCorporateBatchImportCommandHandler(
            _contractRepo, _batchRepo, _caseRepo, _excelService, _currentUser, _clock);

        var validateResult = await validateHandler.Handle(
            new ValidateCorporateBatchImportCommand(ContractId, "NhanSu_Dot1.xlsx", xlsxBytes),
            CancellationToken.None);

        Assert.True(validateResult.IsSuccess);
        var job = validateResult.Value;
        Assert.Equal(BatchImportJobStatuses.Validated, job.Status);
        Assert.Equal(4, job.TotalRows);
        Assert.Equal(2, job.ValidRows);
        Assert.Equal(1, job.InvalidRows);
        Assert.Equal(1, job.SkippedRows);

        // SHA-256 duplicate upload must fail with 409 Conflict
        var dupUpload = await validateHandler.Handle(
            new ValidateCorporateBatchImportCommand(ContractId, "NhanSu_Dot1.xlsx", xlsxBytes),
            CancellationToken.None);
        Assert.True(dupUpload.IsFailure);
        Assert.Equal(ErrorType.Conflict, dupUpload.Error.Type);

        // Error report export must produce valid Excel containing the 2 bad rows
        var exportHandler = new ExportCorporateBatchErrorReportQueryHandler(_batchRepo, _excelService);
        var exportResult = await exportHandler.Handle(new ExportCorporateBatchErrorReportQuery(job.Id), CancellationToken.None);
        Assert.True(exportResult.IsSuccess);
        using (var errWb = new XLWorkbook(new MemoryStream(exportResult.Value.Content)))
        {
            var ws = errWb.Worksheet(1);
            Assert.Equal("INVALID", ws.Cell(4, 11).GetString());
            Assert.Equal("SKIPPED_DUPLICATE", ws.Cell(5, 11).GetString());
        }

        // Cancel VALIDATED job -> allows re-uploading the exact same file hash
        var cancelHandler = new CancelCorporateBatchImportCommandHandler(_batchRepo, _auditWriter);
        var cancelResult = await cancelHandler.Handle(new CancelCorporateBatchImportCommand(job.Id, "HR chỉnh lại file"), CancellationToken.None);
        Assert.True(cancelResult.IsSuccess);
        Assert.Equal(BatchImportJobStatuses.Cancelled, cancelResult.Value.Status);

        var reuploadResult = await validateHandler.Handle(
            new ValidateCorporateBatchImportCommand(ContractId, "NhanSu_Dot1.xlsx", xlsxBytes),
            CancellationToken.None);
        Assert.True(reuploadResult.IsSuccess);
        var activeJobId = reuploadResult.Value.Id;

        // Commit valid rows -> creates 2 REGISTERED / CONTRACT_DEBT cases with gender-matched packages
        var commitHandler = new CommitCorporateBatchImportCommandHandler(
            _batchRepo, _patientRepo, _caseRepo, _specialtyLookup, _diagGateway, _auditWriter, _currentUser, _clock);
        var commitResult = await commitHandler.Handle(new CommitCorporateBatchImportCommand(activeJobId), CancellationToken.None);

        Assert.True(commitResult.IsSuccess);
        Assert.Equal(BatchImportJobStatuses.PartiallyImported, commitResult.Value.Status);
        Assert.Equal(2, commitResult.Value.ImportedRows);
        Assert.Equal(2, _caseRepo.Items.Count);

        var maleCase = Assert.Single(_caseRepo.Items, c => c.Patient.Gender == PatientGenders.Male);
        var femaleCase = Assert.Single(_caseRepo.Items, c => c.Patient.Gender == PatientGenders.Female);
        Assert.Equal(MalePkgId, maleCase.ServicePackageId);
        Assert.Equal(450000m, maleCase.PackagePriceSnapshot);
        Assert.Equal(CaseBillingStatuses.ContractDebt, maleCase.BillingStatus);
        Assert.Equal(ExamCaseStatuses.Registered, maleCase.Status);
        Assert.Null(maleCase.HistoryDeclaredAt);
        Assert.Single(maleCase.Stations);

        Assert.Equal(FemalePkgId, femaleCase.ServicePackageId);
        Assert.Equal(520000m, femaleCase.PackagePriceSnapshot);
        Assert.Equal(2, femaleCase.Stations.Count);

        // Exam-day Check-In on femaleCase -> IN_PROGRESS + CORPORATE_DEBT CONFIRMED billing record
        var checkInHandler = new CheckInCorporateCaseCommandHandler(
            _caseRepo, _specialtyLookup, _diagGateway, _billingGateway, _auditWriter, _currentUser, _clock);

        var checkInResult = await checkInHandler.Handle(
            new CheckInCorporateCaseCommand(femaleCase.Id, null),
            CancellationToken.None);

        Assert.True(checkInResult.IsSuccess);
        Assert.Equal(ExamCaseStatuses.InProgress, checkInResult.Value.Status);
        Assert.NotNull(checkInResult.Value.HistoryDeclaredAt);
        Assert.Single(_billingGateway.Records, r => r.ExamCaseId == femaleCase.Id && r.PaymentMethod == "CORPORATE_DEBT" && r.Amount == 520000m);

        // Double check-in must fail with 409 Conflict
        var doubleCheckIn = await checkInHandler.Handle(new CheckInCorporateCaseCommand(femaleCase.Id, null), CancellationToken.None);
        Assert.True(doubleCheckIn.IsFailure);
        Assert.Equal(ErrorType.Conflict, doubleCheckIn.Error.Type);
    }

    private static byte[] BuildTestWorkbook()
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("NhanSu");
        ws.Cell(1, 1).Value = "CCCD";
        ws.Cell(1, 2).Value = "Họ tên";
        ws.Cell(1, 3).Value = "Ngày sinh";
        ws.Cell(1, 4).Value = "Giới tính";
        ws.Cell(1, 5).Value = "SĐT";
        ws.Cell(1, 6).Value = "Tỉnh/TP";
        ws.Cell(1, 7).Value = "Xã/Phường";

        // Row 1 (valid male)
        ws.Cell(2, 1).Value = "089088003344";
        ws.Cell(2, 2).Value = "Lê Quốc Cường";
        ws.Cell(2, 3).Value = "10/02/1988";
        ws.Cell(2, 4).Value = "MALE";
        ws.Cell(2, 5).Value = "0912345003";
        ws.Cell(2, 6).Value = "Tỉnh An Giang";
        ws.Cell(2, 7).Value = "Phường Mỹ Thới";

        // Row 2 (valid female)
        ws.Cell(3, 1).Value = "089196002233";
        ws.Cell(3, 2).Value = "Trần Thị Mỹ Linh";
        ws.Cell(3, 3).Value = "22/11/1996";
        ws.Cell(3, 4).Value = "FEMALE";
        ws.Cell(3, 5).Value = "0912345002";
        ws.Cell(3, 6).Value = "Tỉnh An Giang";
        ws.Cell(3, 7).Value = "Phường Mỹ Quý";

        // Row 3 (invalid: bad CCCD + under 18)
        ws.Cell(4, 1).Value = "089123";
        ws.Cell(4, 2).Value = "Nguyễn Văn Sai";
        ws.Cell(4, 3).Value = "01/05/2010";
        ws.Cell(4, 4).Value = "MALE";
        ws.Cell(4, 5).Value = "0900000000";
        ws.Cell(4, 6).Value = "Tỉnh An Giang";
        ws.Cell(4, 7).Value = "Phường Mỹ Bình";

        // Row 4 (duplicate CCCD of Row 1)
        ws.Cell(5, 1).Value = "089088003344";
        ws.Cell(5, 2).Value = "Lê Quốc Cường";
        ws.Cell(5, 3).Value = "10/02/1988";
        ws.Cell(5, 4).Value = "MALE";
        ws.Cell(5, 5).Value = "0912345003";
        ws.Cell(5, 6).Value = "Tỉnh An Giang";
        ws.Cell(5, 7).Value = "Phường Mỹ Thới";

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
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
        public string? Username => "letan01";
        public IReadOnlyList<string> Roles => roles;
        public string? IpAddress => "127.0.0.1";
        public string? TraceId => "test-trace";
        public bool IsInRole(string role) => roles.Contains(role);
    }
    private sealed class RecordingAuditLogWriter : IAuditLogWriter
    {
        public List<AuditLogEntry> Entries { get; } = [];
        public Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default) { Entries.Add(entry); return Task.CompletedTask; }
    }
    private sealed class InMemoryContractRepository : ICorporateContractRepository
    {
        private readonly List<CorporateContract> _items = [];
        public Task<IReadOnlyList<CorporateContract>> ListAsync(string? status, string? search, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CorporateContract>>(_items);
        public Task<CorporateContract?> GetByIdWithPackagesAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(c => c.Id == id));
        public Task<bool> ExistsByCodeAsync(string contractCode, Guid? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(_items.Any(c => c.ContractCode == contractCode));
        public void Add(CorporateContract contract) => _items.Add(contract);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
    private sealed class InMemoryBatchImportRepository : IBatchImportRepository
    {
        private readonly List<BatchImportJob> _jobs = [];
        public Task<BatchImportJob?> GetByIdWithDetailsAsync(Guid batchId, CancellationToken cancellationToken = default) => Task.FromResult(_jobs.FirstOrDefault(j => j.Id == batchId));
        public Task<bool> ExistsActiveByHashAsync(Guid corporateContractId, string fileHashSha256, CancellationToken cancellationToken = default) =>
            Task.FromResult(_jobs.Any(j => j.CorporateContractId == corporateContractId && j.FileHashSha256 == fileHashSha256 && j.Status != BatchImportJobStatuses.Cancelled && j.Status != BatchImportJobStatuses.Failed));
        public void AddJob(BatchImportJob job) => _jobs.Add(job);
        public void AddRows(IEnumerable<BatchImportRow> rows) { }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
    private sealed class InMemoryPatientRepository : IPatientRepository
    {
        private readonly List<Patient> _items = [];
        public Task<IReadOnlyList<Patient>> SearchAsync(string? search, string? citizenId, string? fullName, string? phoneNumber, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Patient>>(_items);
        public Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(p => p.Id == id));
        public Task<Patient?> GetByIdentityAsync(string citizenIdType, string nationalityCode, string citizenId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(p => p.CitizenIdType == citizenIdType && p.NationalityCode == nationalityCode && p.CitizenId == citizenId));
        public Task<bool> ExistsByIdentityAsync(string citizenIdType, string nationalityCode, string citizenId, Guid? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void Add(Patient patient) => _items.Add(patient);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
    private sealed class InMemoryExamCaseRepository : IExamCaseRepository
    {
        public List<ExamCase> Items { get; } = [];
        public Task<IReadOnlyList<ExamCase>> ListAsync(ExamCaseListFilter filter, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExamCase>>(Items);
        public Task<ExamCase?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Items.FirstOrDefault(x => x.Id == id));
        public Task<bool> HasOpenCaseForPurposeAsync(Guid patientId, string purposeType, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(x => x.PatientId == patientId && x.PurposeType == purposeType && ExamCaseStatuses.OpenStatuses.Contains(x.Status)));
        public Task<bool> HasActiveCaseInContractAsync(Guid corporateContractId, Guid patientId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(x => x.CorporateContractId == corporateContractId && x.PatientId == patientId && x.Status != ExamCaseStatuses.Cancelled));
        public Task<IReadOnlySet<string>> GetActiveCitizenIdsInContractAsync(Guid corporateContractId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<string>>(Items.Where(x => x.CorporateContractId == corporateContractId && x.Status != ExamCaseStatuses.Cancelled).Select(x => x.Patient.CitizenId).ToHashSet());
        public Task<IReadOnlySet<Guid>> GetPatientIdsWithOpenCaseForPurposeAsync(IReadOnlyCollection<Guid> patientIds, string purposeType, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
        public Task<IReadOnlyList<string>> GenerateNextCaseCodesAsync(int year, int count, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(Enumerable.Range(1, count).Select(i => $"{Items.Count + i:D4}/GKSK-{year}").ToList());
        public void Add(ExamCase examCase) => Items.Add(examCase);
        public void AddStations(IEnumerable<StationExecution> stations)
        {
            foreach (var s in stations)
            {
                Items.First(c => c.Id == s.ExamCaseId).Stations.Add(s);
            }
        }
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
    private sealed class FakeSpecialtyLookup : ISpecialtyLookup
    {
        private readonly Dictionary<Guid, SpecialtyLookupDto> _items = new()
        {
            [NgoaiId] = new SpecialtyLookupDto(NgoaiId, null, "NGOAI", "Ngoại khoa", true, 60000m, true),
            [SanPkId] = new SpecialtyLookupDto(SanPkId, null, "SAN_PK", "Sản phụ khoa", true, 80000m, true)
        };
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(ids.Distinct().Where(_items.ContainsKey).ToDictionary(id => id, id => _items[id]));
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>(_items.Values.ToList());
    }
    private sealed class FakeDiagnosticOrderGateway : IDiagnosticOrderGateway
    {
        private readonly List<DiagnosticOrderSummaryDto> _orders = [];
        public Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(CreateInitialDiagnosticOrdersRequest request, CancellationToken cancellationToken = default)
        {
            var created = request.Items.Select(i =>
            {
                var dto = new DiagnosticOrderSummaryDto(Guid.NewGuid(), request.ExamCaseId, null, i.DiagnosticServiceId, "CLS_GLU", "BIOCHEMISTRY", "Glucose", 0m, "mmol/L", "3.9 - 6.4 mmol/L", i.OrderSource, true, "ORDERED", null, null, null, "NORMAL", null, request.OrderedByUserId, DateTimeOffset.UtcNow, null, null);
                _orders.Add(dto);
                return dto;
            }).ToList();
            return Task.FromResult(Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>(created));
        }
        public Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DiagnosticOrderSummaryDto>>(_orders.Where(o => o.ExamCaseId == examCaseId).ToList());
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>>(new Dictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>());
        public Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DiagnosticCaseReadinessSummaryDto(examCaseId, 0, 0, 0, 0, [], []));
        public Task CancelPendingOrdersByExamCaseAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
    private sealed class FakeBillingGateway : IBillingGateway
    {
        public List<BillingPaymentDto> Records { get; } = [];
        public Task<BillingPaymentDto?> GetConfirmedPaymentByCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Records.FirstOrDefault(r => r.ExamCaseId == examCaseId && r.Status == "CONFIRMED"));
        public Task<IReadOnlyList<BillingPaymentDto>> ListPaymentsByCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BillingPaymentDto>>(Records.Where(r => r.ExamCaseId == examCaseId).ToList());
        public Task<Result<BillingPaymentDto>> RecordCorporateDebtConfirmationAsync(Guid examCaseId, decimal amount, Guid confirmedByUserId, CancellationToken cancellationToken = default)
        {
            var dto = new BillingPaymentDto(Guid.NewGuid(), examCaseId, $"CN-2026-{Records.Count + 1:D4}", "CORPORATE_DEBT", amount, "CONFIRMED", confirmedByUserId, DateTimeOffset.UtcNow);
            Records.Add(dto);
            return Task.FromResult(Result.Success(dto));
        }
    }
}
