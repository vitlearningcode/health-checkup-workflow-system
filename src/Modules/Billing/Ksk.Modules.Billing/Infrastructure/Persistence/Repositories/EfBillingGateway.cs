using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Billing.Domain;
using Ksk.Modules.Billing.Domain.Entities;
using Ksk.Modules.Billing.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Billing.Infrastructure.Persistence.Repositories;

internal sealed class EfBillingGateway(
    BillingDbContext dbContext,
    IPaymentRecordRepository paymentRecordRepository,
    IClock clock) : IBillingGateway
{
    public async Task<BillingPaymentDto?> GetConfirmedPaymentByCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var record = await paymentRecordRepository.GetConfirmedByExamCaseIdAsync(examCaseId, cancellationToken);
        return record is null ? null : ToDto(record);
    }

    public async Task<IReadOnlyList<BillingPaymentDto>> ListPaymentsByCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default)
    {
        var records = await dbContext.PaymentRecords
            .AsNoTracking()
            .Where(p => p.ExamCaseId == examCaseId)
            .OrderByDescending(p => p.ConfirmedAt)
            .ToListAsync(cancellationToken);

        return records.Select(ToDto).ToList();
    }

    public async Task<Result<BillingPaymentDto>> RecordCorporateDebtConfirmationAsync(
        Guid examCaseId,
        decimal amount,
        Guid confirmedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (amount < 0)
        {
            return Error.Validation("Billing.InvalidAmount", "Số tiền ghi nhận công nợ đoàn không hợp lệ.");
        }

        if (await paymentRecordRepository.HasConfirmedPaymentAsync(examCaseId, cancellationToken))
        {
            return Error.Conflict(
                "Billing.AlreadyConfirmed",
                "Hồ sơ khám đoàn này đã được xác nhận ghi nhận công nợ trước đó.");
        }

        var now = clock.UtcNow;
        var receiptCode = await paymentRecordRepository.GenerateNextReceiptCodeAsync("CN", now.Year, cancellationToken);

        var record = new PaymentRecord
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCaseId,
            ReceiptCode = receiptCode,
            PaymentMethod = PaymentMethods.CorporateDebt,
            Amount = amount,
            Status = PaymentStatuses.Confirmed,
            ConfirmedBy = confirmedByUserId,
            ConfirmedAt = now
        };

        paymentRecordRepository.Add(record);
        await paymentRecordRepository.SaveChangesAsync(cancellationToken);

        return ToDto(record);
    }

    private static BillingPaymentDto ToDto(PaymentRecord p) =>
        new(p.Id, p.ExamCaseId, p.ReceiptCode, p.PaymentMethod, p.Amount, p.Status, p.ConfirmedBy, p.ConfirmedAt);
}
