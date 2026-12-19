using System.Text.Json;
using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Billing.Domain;
using Ksk.Modules.Billing.Domain.Entities;
using Ksk.Modules.Billing.Domain.Repositories;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Billing.Application.Payments.ConfirmPayment;

internal sealed class ConfirmGatekeepingPaymentCommandHandler(
    IPaymentRecordRepository paymentRecordRepository,
    IExamCaseBillingGateway examCaseBillingGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<ConfirmGatekeepingPaymentCommand, Result<BillingPaymentDto>>
{
    public async Task<Result<BillingPaymentDto>> Handle(
        ConfirmGatekeepingPaymentCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được thu ngân đang thực hiện thao tác.");
        }

        var snapshot = await examCaseBillingGateway.GetCaseBillingSnapshotAsync(
            request.ExamCaseId,
            cancellationToken);

        if (snapshot is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        if (snapshot.Status == "CANCELLED")
        {
            return Error.Unprocessable(
                "Billing.CaseCancelled",
                $"Hồ sơ '{snapshot.CaseCode}' đã bị hủy, không thể xác nhận thu phí.");
        }

        if (snapshot.ExamMode != "INDIVIDUAL" || snapshot.BillingStatus == "CONTRACT_DEBT")
        {
            return Error.Unprocessable(
                "Billing.CorporateDebtCase",
                $"Hồ sơ '{snapshot.CaseCode}' thuộc diện khám đoàn công nợ hợp đồng, không thu phí cổng vào tại quầy thu ngân.");
        }

        if (snapshot.BillingStatus == "PAID" ||
            await paymentRecordRepository.HasConfirmedPaymentAsync(snapshot.ExamCaseId, cancellationToken))
        {
            return Error.Conflict(
                "Billing.AlreadyPaid",
                $"Hồ sơ '{snapshot.CaseCode}' đã được xác nhận thanh toán trước đó.");
        }

        if (snapshot.Status != "REGISTERED")
        {
            return Error.Unprocessable(
                "Billing.InvalidCaseState",
                $"Chỉ cho phép thu phí cổng vào khi hồ sơ ở trạng thái REGISTERED (trạng thái hiện tại: '{snapshot.Status}').");
        }

        if (request.Amount.HasValue && request.Amount.Value != snapshot.TotalAmount)
        {
            return Error.Unprocessable(
                "Billing.AmountMismatch",
                $"Số tiền thu ({request.Amount.Value:N0} đ) không khớp với tổng chi phí hồ sơ ({snapshot.TotalAmount:N0} đ).");
        }

        var now = clock.UtcNow;
        var receiptCode = await paymentRecordRepository.GenerateNextReceiptCodeAsync("PT", now.Year, cancellationToken);
        var paymentMethod = request.PaymentMethod.Trim().ToUpperInvariant();

        var record = new PaymentRecord
        {
            Id = Guid.NewGuid(),
            ExamCaseId = snapshot.ExamCaseId,
            ReceiptCode = receiptCode,
            PaymentMethod = paymentMethod,
            Amount = snapshot.TotalAmount,
            Status = PaymentStatuses.Confirmed,
            ConfirmedBy = actorUserId.Value,
            ConfirmedAt = now
        };

        // Unlock case first or save receipt?
        // Unlocking case validates state and sets REGISTERED -> IN_PROGRESS & PAID; if unlock fails, nothing is committed in Billing.
        var unlockResult = await examCaseBillingGateway.UnlockCaseAfterPaymentAsync(snapshot.ExamCaseId, cancellationToken);
        if (unlockResult.IsFailure)
        {
            return unlockResult.Error;
        }

        paymentRecordRepository.Add(record);
        await paymentRecordRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "CONFIRM_GATEKEEPING_PAYMENT",
                EntitySchema: "billing",
                EntityName: "payment_records",
                EntityId: record.Id,
                Reason: $"Xác nhận thanh toán đầu vào cho hồ sơ {snapshot.CaseCode} — Biên lai {record.ReceiptCode}",
                BeforeSnapshot: JsonSerializer.Serialize(new
                {
                    snapshot.CaseCode,
                    Status = "REGISTERED",
                    BillingStatus = "UNPAID"
                }),
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    record.ReceiptCode,
                    record.PaymentMethod,
                    record.Amount,
                    record.Status,
                    CaseStatus = "IN_PROGRESS",
                    BillingStatus = "PAID"
                })),
            cancellationToken);

        return new BillingPaymentDto(
            record.Id,
            record.ExamCaseId,
            record.ReceiptCode,
            record.PaymentMethod,
            record.Amount,
            record.Status,
            record.ConfirmedBy,
            record.ConfirmedAt);
    }
}
