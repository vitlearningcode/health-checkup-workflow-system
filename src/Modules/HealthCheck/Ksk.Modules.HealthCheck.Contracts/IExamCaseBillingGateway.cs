using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Contracts;

/// <summary>
/// Cross-module contract allowing <c>Billing</c> to read Upfront Intake Billing pending cases
/// and unlock <c>REGISTERED -> IN_PROGRESS</c> once gatekeeping payment is confirmed.
/// </summary>
public interface IExamCaseBillingGateway
{
    Task<IReadOnlyList<PendingBillingCaseDto>> ListPendingGatekeepingCasesAsync(
        string? search,
        CancellationToken cancellationToken = default);

    Task<ExamCaseBillingSnapshotDto?> GetCaseBillingSnapshotAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);

    Task<Result> UnlockCaseAfterPaymentAsync(
        Guid examCaseId,
        CancellationToken cancellationToken = default);
}
