using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Reporting.Dashboard;
using Ksk.Modules.HealthCheck.Application.Reporting.Excel;
using Ksk.Modules.HealthCheck.Application.Reporting.Pdf;
using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.HealthCheck.Infrastructure.Excel;
using Ksk.Modules.HealthCheck.Infrastructure.Pdf;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Reporting;

public sealed class ReportingPdfExcelAndDashboardTests
{
    private static readonly Guid NoiTuanHoanId = Guid.Parse("00000003-0000-4000-8000-000000000002");
    private static readonly Guid SanPkId = Guid.Parse("00000003-0000-4000-8000-000000000011");
    private static readonly Guid MatId = Guid.Parse("00000003-0000-4000-8000-000000000012");
    private static readonly Guid DocId = Guid.Parse("00000002-0000-4000-8000-000000000002");

    [Fact]
    public void QuestPdfMau03Export_ShouldRenderValidVietnamesePdf_ForSupersededV1AndAmendedV2()
    {
        var pdfService = new QuestPdfMau03ExportService();

        // Enforce Linux-CI-equivalent strict font/glyph validation
        Assert.False(QuestPDF.Settings.UseSystemFonts);
        Assert.True(QuestPDF.Settings.ThrowOnMissingTextGlyphs);

        var (examCase, v1, v2, snapshot, history, specialties, paramDefs, practitioners, orders) = BuildRichMau03Fixtures();

        var v1Bytes = pdfService.GenerateMau03Pdf(new Mau03PdfExportModel(
            examCase, v1, snapshot, history, specialties, paramDefs, practitioners, orders));

        Assert.True(v1Bytes.Length > 1000);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(v1Bytes, 0, 5));

        var v2Bytes = pdfService.GenerateMau03Pdf(new Mau03PdfExportModel(
            examCase, v2, snapshot, history, specialties, paramDefs, practitioners, orders));

        Assert.True(v2Bytes.Length > 1000);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(v2Bytes, 0, 5));
    }

    [Fact]
    public async Task ExportExamCaseMau03PdfHandler_ShouldRejectCaseWithoutConclusions()
    {
        var (examCase, _, _, _, _, specialties, _, practitioners, orders) = BuildRichMau03Fixtures();
        examCase.ConclusionVersions.Clear();
        examCase.Status = ExamCaseStatuses.ReadyForConclusion;

        var handler = new ExportExamCaseMau03PdfQueryHandler(
            new StubConclusionRepo(examCase),
            new StubSpecialtyLookup(specialties),
            new StubPractitionerLookup(practitioners),
            new StubDiagnosticGateway(orders),
            new QuestPdfMau03ExportService());

        var result = await handler.Handle(new ExportExamCaseMau03PdfQuery(examCase.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Report.ConclusionMissing", result.Error.Code);
    }

    [Fact]
    public void ClosedXmlCorporateSummaryReport_ShouldProduceTwoReadableSheets_AndPreserveLeadingZeroCccd()
    {
        var service = new ClosedXmlCorporateSummaryExcelService();
        var model = new CorporateSummaryReportModel(
            ContractCode: "HD-KSK-2026-001",
            CompanyName: "Công ty TNHH Chế biến Thủy sản Mỹ Quý",
            TaxCode: "1601234567",
            ContactPerson: "Nguyễn Thị Thu Hà",
            ContactPhone: "02963889900",
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: new DateOnly(2027, 1, 31),
            ExpectedHeadcount: 50,
            TotalImportedCases: 2,
            CheckedInCount: 2,
            InProgressCount: 1,
            ConcludedCount: 1,
            CancelledCount: 0,
            ClassificationCounts: new Dictionary<int, int> { [1] = 0, [2] = 1, [3] = 0, [4] = 0, [5] = 0 },
            Employees:
            [
                new CorporateSummaryEmployeeRowDto(
                    1, "0003/GKSK-2026", "089088003344", "Lê Quốc Cường", "Nam",
                    new DateOnly(1988, 2, 10), "CONCLUDED_LOCKED", 2, "Gan nhiễm mỡ độ I",
                    new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.FromHours(7)), 1)
            ]);

        var bytes = service.GenerateSummaryReport(model);
        Assert.True(bytes.Length > 0);

        using var wb = new XLWorkbook(new MemoryStream(bytes));
        Assert.Equal(2, wb.Worksheets.Count);
        var summaryWs = wb.Worksheet("Tong_Hop");
        var listWs = wb.Worksheet("Danh_Sach_Ket_Qua");

        Assert.Equal("HD-KSK-2026-001", summaryWs.Cell(3, 2).GetString());
        Assert.Equal(50, summaryWs.Cell(10, 2).GetValue<int>());
        Assert.Equal(1, summaryWs.Cell(11, 4).GetValue<int>()); // Loại II

        Assert.Equal("089088003344", listWs.Cell(2, 3).GetString());
        Assert.Equal("Loại 2", listWs.Cell(2, 8).GetString());
        Assert.Equal(1, listWs.Cell(2, 11).GetValue<int>());
    }

    [Fact]
    public async Task DashboardOverviewHandler_ShouldAggregateCrossModuleMetrics_Accurately()
    {
        var contractId = Guid.Parse("00000011-0000-4000-8000-000000000001");
        var raw = new HealthCheckDashboardRawData(
            FilteredCaseIds: [Guid.NewGuid(), Guid.NewGuid()],
            TotalCases: 10,
            RegisteredCount: 2,
            InProgressCount: 2,
            ReadyForConclusionCount: 1,
            ConcludedLockedCount: 4,
            AmendedCount: 0,
            CancelledCount: 1,
            IndividualCaseCount: 6,
            CorporateCaseCount: 4,
            PackageRevenueTotal: 4500000m,
            SupplementalStationValue: 180000m,
            ClassificationCounts: new Dictionary<short, int> { [1] = 1, [2] = 2, [3] = 1 },
            OnDemandConcludedCount: 1,
            DailyVolume: [new DailyVolumePointDto(new DateOnly(2026, 12, 20), 5, 2)],
            StationQueues: [(MatId, 3, 1), (NoiTuanHoanId, 1, 0)],
            CorporateProgress:
            [
                new CorporateContractProgressDto(contractId, "HD-KSK-2026-001", "Thủy sản Mỹ Quý", "ACTIVE", 50, 4, 3, 2, 0, 4.0m)
            ]);

        var billingSummary = new BillingRevenueSummaryDto(
            ConfirmedCashRevenue: 1200000m,
            ConfirmedBankTransferRevenue: 1800000m,
            ConfirmedTotalPaidRevenue: 3000000m,
            ConfirmedCorporateDebtTotal: 1500000m,
            ConfirmedPaidReceiptCount: 5,
            ConfirmedCorporateDebtCount: 3);

        var diagSummary = new DiagnosticsReportingSummaryDto(
            SupplementalDiagnosticValue: 240000m,
            TotalPendingOrders: 4,
            TotalResultedOrders: 12,
            TotalAbnormalOrders: 2,
            CategoryMetrics: [new DiagnosticCategoryQueueMetricDto("BIOCHEMISTRY", 3, 8, 1)]);

        var specialties = new Dictionary<Guid, SpecialtyLookupDto>
        {
            [MatId] = new(MatId, null, "MAT", "Mắt", true, 60000m, true, 12),
            [NoiTuanHoanId] = new(NoiTuanHoanId, null, "NOI_TUAN_HOAN", "a. Tuần hoàn", true, 50000m, true, 2)
        };

        var handler = new GetManagementDashboardOverviewQueryHandler(
            new StubDashboardQueries(raw),
            new StubBillingReportingGateway(billingSummary),
            new StubDiagnosticsReportingGateway(diagSummary),
            new StubSpecialtyLookup(specialties),
            new FakeClock(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(7))));

        var result = await handler.Handle(
            new GetManagementDashboardOverviewQuery(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 21), null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var dto = result.Value;
        Assert.Equal(44.4m, dto.Kpis.CompletionRatePercent); // 4 / (10 - 1) = 44.4%
        Assert.Equal(3000000m, dto.Kpis.GatekeepingPaidRevenue);
        Assert.Equal(1500000m, dto.Kpis.CorporateDebtTotal);
        Assert.Equal(4920000m, dto.Kpis.TotalProjectedValue); // 4.5M + 180k + 240k
        Assert.Equal(6, dto.ClassificationDistribution.Count);
        Assert.Equal("MAT", dto.StationBottlenecks[0].SpecialtyCode);
        Assert.Equal(4, dto.StationBottlenecks[0].WaitingTotal);
        Assert.Single(dto.DiagnosticBottlenecks);
        Assert.Single(dto.CorporateContractsProgress);
    }

    private static (
        ExamCase ExamCase,
        ConclusionVersion V1,
        ConclusionVersion V2,
        PatientSnapshotDto Snapshot,
        MedicalHistoryPayloadDto History,
        Dictionary<Guid, SpecialtyLookupDto> Specialties,
        Dictionary<Guid, ClinicalParameterDef> ParamDefs,
        Dictionary<Guid, PractitionerLookupDto> Practitioners,
        List<DiagnosticOrderSummaryDto> Orders) BuildRichMau03Fixtures()
    {
        const string vnStressText = "ẮẰẲẴẶẤẦẨẪẬĐẾỀỂỄỆỐỒỔỖỘỚỜỞỠỢỨỪỬỮỰỲỶỸỴ ắằẳẵặấầẩẫậđếềểễệốồổỗộớờởỡợứừửữựỳỷỹỵ";
        var caseId = Guid.NewGuid();
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            CitizenIdType = "CCCD",
            NationalityCode = "VN",
            CitizenId = "089199004455",
            FullName = "Phạm Ngọc Bích Trâm",
            DateOfBirth = new DateOnly(1999, 7, 9),
            Gender = "FEMALE",
            CurrentProvince = "Tỉnh An Giang",
            CurrentWard = "Phường Mỹ Bình",
            CurrentStreetAddress = "18 Đường Tôn Đức Thắng"
        };

        var snapshot = PatientSnapshotDto.FromPatient(patient);
        var history = MedicalHistoryPayloadDto.CreateDefault() with
        {
            OtherDiseaseDetails = vnStressText,
            ObstetricHistory = "Para 0000"
        };

        var v1 = new ConclusionVersion
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseId,
            VersionNo = 1,
            IsCurrent = false,
            SuggestedClassification = 2,
            FinalClassification = 2,
            CurrentDiseasesSummary = "Thừa cân nhẹ",
            Recommendations = "Tập thể dục đều đặn",
            RuleEvaluationSnapshotJson = "{}",
            ConcludedBy = DocId,
            ConcludedAt = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.FromHours(7))
        };

        var v2 = new ConclusionVersion
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseId,
            VersionNo = 2,
            IsCurrent = true,
            SupersedesId = v1.Id,
            SuggestedClassification = 3,
            FinalClassification = 3,
            CurrentDiseasesSummary = $"Tăng đường huyết đói — {vnStressText}",
            Recommendations = "Khám chuyên khoa Nội tiết, kiểm tra HbA1c",
            AmendmentReason = "Đính chính bổ sung kết quả Glucose đói 7.8 mmol/L",
            RuleEvaluationSnapshotJson = "{}",
            ConcludedBy = DocId,
            ConcludedAt = new DateTimeOffset(2026, 12, 20, 14, 30, 0, TimeSpan.FromHours(7))
        };

        var paramId = Guid.NewGuid();
        var paramDefs = new Dictionary<Guid, ClinicalParameterDef>
        {
            [paramId] = new()
            {
                Id = paramId,
                SpecialtyId = NoiTuanHoanId,
                ParamCode = "TH_HEART_RATE",
                ParamName = "Nhịp tim khi khám",
                DataType = ClinicalParameterDataTypes.Numeric,
                Unit = "lần/phút"
            }
        };

        var examCase = new ExamCase
        {
            Id = caseId,
            CaseCode = "0006/GKSK-2026",
            PatientId = patient.Id,
            Patient = patient,
            PatientSnapshotJson = JsonSerializer.Serialize(snapshot, KskJsonOptions.CamelCase),
            MedicalHistoryJson = JsonSerializer.Serialize(history, KskJsonOptions.CamelCase),
            PurposeType = ExamPurposeTypes.Periodic,
            Status = ExamCaseStatuses.ConcludedLocked,
            ValidUntilDate = new DateOnly(2027, 12, 20),
            VitalSign = new VitalSign
            {
                Id = Guid.NewGuid(),
                ExamCaseId = caseId,
                HeightCm = 162.5m,
                WeightKg = 61.0m,
                Bmi = 23.1m,
                PulseRate = 76,
                SystolicBp = 122,
                DiastolicBp = 78,
                PhysicalClassification = 2,
                RecordedBy = DocId
            },
            Stations =
            [
                new StationExecution
                {
                    Id = Guid.NewGuid(),
                    ExamCaseId = caseId,
                    SpecialtyId = NoiTuanHoanId,
                    Status = StationStatuses.Completed,
                    SpecialtyClassification = 2,
                    SpecialtyConclusion = "Tim đều, tiếng tim rõ",
                    PractitionerId = DocId,
                    Observations = [new ClinicalObservation { Id = Guid.NewGuid(), ParameterDefId = paramId, ValueNumeric = 76m, AbnormalFlag = "NORMAL" }]
                },
                new StationExecution
                {
                    Id = Guid.NewGuid(),
                    ExamCaseId = caseId,
                    SpecialtyId = SanPkId,
                    Status = StationStatuses.Exempted,
                    AllowExemption = true,
                    ExemptionReason = "Người khám xác nhận xin miễn khám phụ khoa",
                    PractitionerId = DocId
                },
                new StationExecution
                {
                    Id = Guid.NewGuid(),
                    ExamCaseId = caseId,
                    SpecialtyId = MatId,
                    Status = StationStatuses.Completed,
                    SpecialtyClassification = 1,
                    SpecialtyConclusion = "Thị lực hai mắt 10/10",
                    PractitionerId = DocId
                }
            ],
            ConclusionVersions = [v1, v2]
        };

        var specialties = new Dictionary<Guid, SpecialtyLookupDto>
        {
            [NoiTuanHoanId] = new(NoiTuanHoanId, null, "NOI_TUAN_HOAN", "a. Tuần hoàn", true, 50000m, true, 2),
            [SanPkId] = new(SanPkId, null, "SAN_PK", "Sản phụ khoa", true, 80000m, true, 11),
            [MatId] = new(MatId, null, "MAT", "Mắt", true, 60000m, true, 12)
        };

        var practitioners = new Dictionary<Guid, PractitionerLookupDto>
        {
            [DocId] = new(DocId, "BS-001", "Nguyễn Minh Tuấn", "Bác sĩ CKII Nội tổng hợp", "001829/AG-GPHN")
        };

        var orders = new List<DiagnosticOrderSummaryDto>
        {
            new(Guid.NewGuid(), caseId, null, Guid.NewGuid(), "CLS_CREA", "BIOCHEMISTRY",
                "Định lượng Creatinin máu", 0m, "µmol/L", "44 - 80 µmol/L",
                "PACKAGE_MANDATORY", true, "RESULTED", 68m, null, null, "NORMAL",
                null, DocId, DateTimeOffset.UtcNow, DocId, DateTimeOffset.UtcNow),
            new(Guid.NewGuid(), caseId, null, Guid.NewGuid(), "CLS_GLU", "BIOCHEMISTRY",
                "Định lượng Glucose máu đói", 0m, "mmol/L", "3.9 - 6.4 mmol/L",
                "PACKAGE_MANDATORY", true, "RESULTED", 7.8m, null, null, "HIGH",
                null, DocId, DateTimeOffset.UtcNow, DocId, DateTimeOffset.UtcNow)
        };

        return (examCase, v1, v2, snapshot, history, specialties, paramDefs, practitioners, orders);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
    }

    private sealed class StubConclusionRepo(ExamCase examCase) : IConclusionRepository
    {
        public Task<IReadOnlyList<ExamCase>> ListQueueCasesAsync(ConclusionQueueFilter filter, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExamCase>>([examCase]);
        public Task<ExamCase?> GetCaseForConclusionAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult<ExamCase?>(examCase);
        public Task<IReadOnlyList<ClinicalParameterDef>> GetTemplateParametersAsync(Guid templateVersionId, string? patientGender, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ClinicalParameterDef>>([]);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<ClinicalParameterDef>>> GetTemplateParametersByTemplateIdsAsync(IReadOnlyCollection<Guid> templateVersionIds, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<ClinicalParameterDef>>>(new Dictionary<Guid, IReadOnlyList<ClinicalParameterDef>>());
        public Task<IReadOnlyList<AuditLog>> ListAuditLogsByEntityIdsAsync(IReadOnlyCollection<Guid> entityIds, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<AuditLog>>([]);
        public Task<bool> PatientExistsAsync(Guid patientId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
        public Task SupersedeAndInsertConclusionAsync(ConclusionVersion? previousCurrentVersion, ConclusionVersion newVersion, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubSpecialtyLookup(Dictionary<Guid, SpecialtyLookupDto> map) : ISpecialtyLookup
    {
        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(map.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, SpecialtyLookupDto>>(ids.Distinct().Where(map.ContainsKey).ToDictionary(id => id, id => map[id]));
        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>(map.Values.ToList());
    }

    private sealed class StubPractitionerLookup(Dictionary<Guid, PractitionerLookupDto> map) : IPractitionerLookup
    {
        public Task<PractitionerLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(map.GetValueOrDefault(id));
        public Task<IReadOnlyDictionary<Guid, PractitionerLookupDto>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, PractitionerLookupDto>>(ids.Distinct().Where(map.ContainsKey).ToDictionary(id => id, id => map[id]));
    }

    private sealed class StubDiagnosticGateway(IReadOnlyList<DiagnosticOrderSummaryDto> orders) : IDiagnosticOrderGateway
    {
        public Task<Result<IReadOnlyList<DiagnosticOrderSummaryDto>>> CreateInitialOrdersAsync(CreateInitialDiagnosticOrdersRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success<IReadOnlyList<DiagnosticOrderSummaryDto>>([]));
        public Task<IReadOnlyList<DiagnosticOrderSummaryDto>> GetByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.FromResult(orders);
        public Task<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>> GetByExamCaseIdsAsync(IReadOnlyCollection<Guid> examCaseIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>>(new Dictionary<Guid, IReadOnlyList<DiagnosticOrderSummaryDto>>());
        public Task<DiagnosticCaseReadinessSummaryDto> GetCaseReadinessSummaryAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DiagnosticCaseReadinessSummaryDto(examCaseId, 0, 0, 0, 0, [], []));
        public Task CancelPendingOrdersByExamCaseAsync(Guid examCaseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubDashboardQueries(HealthCheckDashboardRawData data) : IDashboardReadQueries
    {
        public Task<HealthCheckDashboardRawData> GetHealthCheckMetricsAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, Guid? contractId, CancellationToken cancellationToken = default) =>
            Task.FromResult(data);
    }

    private sealed class StubBillingReportingGateway(BillingRevenueSummaryDto summary) : IBillingReportingGateway
    {
        public Task<BillingRevenueSummaryDto> GetRevenueSummaryAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, IReadOnlyCollection<Guid>? examCaseIds = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(summary);
    }

    private sealed class StubDiagnosticsReportingGateway(DiagnosticsReportingSummaryDto summary) : IDiagnosticsReportingGateway
    {
        public Task<DiagnosticsReportingSummaryDto> GetReportingSummaryAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, IReadOnlyCollection<Guid>? examCaseIds = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(summary);
    }
}
