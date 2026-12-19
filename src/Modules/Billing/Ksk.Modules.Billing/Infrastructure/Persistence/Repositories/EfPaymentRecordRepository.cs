using System.Globalization;
using Ksk.Modules.Billing.Domain;
using Ksk.Modules.Billing.Domain.Entities;
using Ksk.Modules.Billing.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Billing.Infrastructure.Persistence.Repositories;

internal sealed class EfPaymentRecordRepository(BillingDbContext dbContext) : IPaymentRecordRepository
{
    public async Task<IReadOnlyList<PaymentRecord>> ListAsync(
        Guid? examCaseId,
        string? paymentMethod,
        string? search,
        CancellationToken cancellationToken = default)
    {
        IQueryable<PaymentRecord> query = dbContext.PaymentRecords.AsNoTracking();

        if (examCaseId.HasValue)
        {
            query = query.Where(p => p.ExamCaseId == examCaseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(paymentMethod))
        {
            var normalizedMethod = paymentMethod.Trim().ToUpperInvariant();
            query = query.Where(p => p.PaymentMethod == normalizedMethod);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => EF.Functions.ILike(p.ReceiptCode, $"%{term}%"));
        }

        return await query
            .OrderByDescending(p => p.ConfirmedAt)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<PaymentRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.PaymentRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<PaymentRecord?> GetConfirmedByExamCaseIdAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default) =>
        await dbContext.PaymentRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.ExamCaseId == examCaseId && p.Status == PaymentStatuses.Confirmed,
                cancellationToken);

    public async Task<bool> HasConfirmedPaymentAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default) =>
        await dbContext.PaymentRecords
            .AsNoTracking()
            .AnyAsync(
                p => p.ExamCaseId == examCaseId && p.Status == PaymentStatuses.Confirmed,
                cancellationToken);

    public async Task<string> GenerateNextReceiptCodeAsync(
        string prefix,
        int year,
        CancellationToken cancellationToken = default)
    {
        var pattern = $"{prefix}-{year}-";
        var existingCodes = await dbContext.PaymentRecords
            .AsNoTracking()
            .Where(p => p.ReceiptCode.StartsWith(pattern))
            .Select(p => p.ReceiptCode)
            .ToListAsync(cancellationToken);

        var maxSeq = 0;
        foreach (var code in existingCodes)
        {
            if (code.Length > pattern.Length &&
                int.TryParse(code[pattern.Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var seq) &&
                seq > maxSeq)
            {
                maxSeq = seq;
            }
        }

        return $"{pattern}{maxSeq + 1:D4}";
    }

    public void Add(PaymentRecord record) => dbContext.PaymentRecords.Add(record);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
