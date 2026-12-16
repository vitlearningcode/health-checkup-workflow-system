using Ksk.Modules.Billing.Application.Payments.ConfirmPayment;
using Ksk.Modules.Billing.Domain;
using Ksk.Modules.Billing.Domain.Entities;
using Ksk.Modules.Billing.Domain.Repositories;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Billing;

public sealed class GatekeepingBillingTests
{
    private static readonly Guid CashierUserId = Guid.Parse("00000001-0000-4000-8000-000000000003");
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.FromHours(7)));
    private readonly FakeCurrentUser _currentUser = new(CashierUserId, [KskRoles.Cashier]);
    private readonly InMemoryPaymentRecordRepository _paymentRepo = new();
    private readonly FakeExamCaseBillingGateway _caseGateway = new();
    private readonly RecordingAuditLogWriter _auditWriter = new();

    [Fact]
    public async Task ConfirmGatekeepingPayment_ShouldCreateConfirmedReceipt_UnlockCase_AndWriteAudit()
    {
        var examCase = CreateCase("0001/GKSK-2026", ExamModes.Individual, ExamCaseStatuses.Registered, CaseBillingStatuses.Unpaid, 350000m);
        _caseGateway.Add(examCase, extraAmount: 60000m);

        var handler = CreateHandler();
        var result = await handler.Handle(
            new ConfirmGatekeepingPaymentCommand(examCase.Id, PaymentMethods.Cash, null),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("PT-2026-0001", result.Value.ReceiptCode);
        Assert.Equal(PaymentMethods.Cash, result.Value.PaymentMethod);
        Assert.Equal(410000m, result.Value.Amount);
        Assert.Equal(PaymentStatuses.Confirmed, result.Value.Status);

        Assert.Equal(ExamCaseStatuses.InProgress, examCase.Status);
        Assert.Equal(CaseBillingStatuses.Paid, examCase.BillingStatus);
        Assert.Equal(2, examCase.RowVersion);
        Assert.Single(_auditWriter.Entries, a => a.Action == "CONFIRM_GATEKEEPING_PAYMENT");
    }

    [Fact]
    public async Task ConfirmGatekeepingPayment_ShouldBlockDuplicatePayment_CorporateDebt_AndCancelledCase()
    {
        // 1. Duplicate payment
        var paidCase = CreateCase("0002/GKSK-2026", ExamModes.Individual, ExamCaseStatuses.Registered, CaseBillingStatuses.Unpaid, 350000m);
        _caseGateway.Add(paidCase, 0m);
        var handler = CreateHandler();
        var first = await handler.Handle(new ConfirmGatekeepingPaymentCommand(paidCase.Id, PaymentMethods.BankTransfer), CancellationToken.None);
        Assert.True(first.IsSuccess);

        var duplicate = await handler.Handle(new ConfirmGatekeepingPaymentCommand(paidCase.Id, PaymentMethods.Cash), CancellationToken.None);
        Assert.True(duplicate.IsFailure);
        Assert.Equal(ErrorType.Conflict, duplicate.Error.Type);

        // 2. Corporate debt case
        var corpCase = CreateCase("0003/GKSK-2026", ExamModes.CorporateBatch, ExamCaseStatuses.Registered, CaseBillingStatuses.ContractDebt, 520000m);
        _caseGateway.Add(corpCase, 0m);
        var corpResult = await handler.Handle(new ConfirmGatekeepingPaymentCommand(corpCase.Id, PaymentMethods.Cash), CancellationToken.None);
        Assert.True(corpResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, corpResult.Error.Type);
        Assert.Equal("Billing.CorporateDebtCase", corpResult.Error.Code);

        // 3. Cancelled case
        var cancelledCase = CreateCase("0004/GKSK-2026", ExamModes.Individual, ExamCaseStatuses.Cancelled, CaseBillingStatuses.Unpaid, 350000m);
        _caseGateway.Add(cancelledCase, 0m);
        var cancelResult = await handler.Handle(new ConfirmGatekeepingPaymentCommand(cancelledCase.Id, PaymentMethods.Cash), CancellationToken.None);
        Assert.True(cancelResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, cancelResult.Error.Type);
        Assert.Equal("Billing.CaseCancelled", cancelResult.Error.Code);
    }

    private ConfirmGatekeepingPaymentCommandHandler CreateHandler() =>
        new(_paymentRepo, _caseGateway, _auditWriter, _currentUser, _clock);

    private static ExamCase CreateCase(string code, string mode, string status, string billingStatus, decimal pkgPrice) =>
        new()
        {
            Id = Guid.NewGuid(),
            CaseCode = code,
            PatientId = Guid.NewGuid(),
            ExamMode = mode,
            PurposeType = "STUDY_OR_WORK",
            Status = status,
            BillingStatus = billingStatus,
            PackagePriceSnapshot = pkgPrice,
            RowVersion = 1,
            Patient = new Patient
            {
                Id = Guid.NewGuid(),
                CitizenId = "089203001122",
                FullName = "Nguyễn Hoàng Nam",
                DateOfBirth = new DateOnly(2003, 4, 18),
                Gender = PatientGenders.Male
            }
        };

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
    }

    private sealed class FakeCurrentUser(Guid userId, IReadOnlyList<string> roles) : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid? UserId => userId;
        public string? Username => "thungan01";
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

    private sealed class InMemoryPaymentRecordRepository : IPaymentRecordRepository
    {
        private readonly List<PaymentRecord> _records = [];
        public Task<IReadOnlyList<PaymentRecord>> ListAsync(Guid? examCaseId, string? paymentMethod, string? search, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PaymentRecord>>(_records);
        public Task<PaymentRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_records.FirstOrDefault(r => r.Id == id));
        public Task<PaymentRecord?> GetConfirmedByExamCaseIdAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_records.FirstOrDefault(r => r.ExamCaseId == examCaseId && r.Status == PaymentStatuses.Confirmed));
        public Task<bool> HasConfirmedPaymentAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_records.Any(r => r.ExamCaseId == examCaseId && r.Status == PaymentStatuses.Confirmed));
        public Task<string> GenerateNextReceiptCodeAsync(string prefix, int year, CancellationToken cancellationToken = default) =>
            Task.FromResult($"{prefix}-{year}-{_records.Count + 1:D4}");
        public void Add(PaymentRecord record) => _records.Add(record);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeExamCaseBillingGateway : IExamCaseBillingGateway
    {
        private readonly Dictionary<Guid, (ExamCase Case, decimal Extra)> _cases = [];

        public void Add(ExamCase ec, decimal extraAmount) => _cases[ec.Id] = (ec, extraAmount);

        public Task<IReadOnlyList<PendingBillingCaseDto>> ListPendingGatekeepingCasesAsync(string? search, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PendingBillingCaseDto>>([]);

        public Task<ExamCaseBillingSnapshotDto?> GetCaseBillingSnapshotAsync(Guid examCaseId, CancellationToken cancellationToken = default)
        {
            if (!_cases.TryGetValue(examCaseId, out var entry))
            {
                return Task.FromResult<ExamCaseBillingSnapshotDto?>(null);
            }

            var (ec, extra) = entry;
            return Task.FromResult<ExamCaseBillingSnapshotDto?>(new ExamCaseBillingSnapshotDto(
                ec.Id, ec.CaseCode, ec.PatientId, ec.Patient.FullName, ec.Patient.CitizenId,
                ec.ExamMode, ec.PurposeType, ec.Status, ec.BillingStatus,
                ec.PackagePriceSnapshot, extra, 0m, ec.PackagePriceSnapshot + extra));
        }

        public Task<Result> UnlockCaseAfterPaymentAsync(Guid examCaseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_cases[examCaseId].Case.UnlockAfterGatekeepingPayment());
    }
}
