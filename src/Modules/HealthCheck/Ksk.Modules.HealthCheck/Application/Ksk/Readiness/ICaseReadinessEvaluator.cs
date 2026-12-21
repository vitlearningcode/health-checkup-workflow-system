using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Readiness;

/// <summary>
/// Evaluates legal readiness guard conditions for concluding an exam case
/// and optionally promotes <c>IN_PROGRESS → READY_FOR_CONCLUSION</c>
/// (or rolls back <c>READY_FOR_CONCLUSION → IN_PROGRESS</c>).
/// </summary>
public interface ICaseReadinessEvaluator
{
    Task<CaseReadinessDto> EvaluateAsync(
        ExamCase examCase,
        CancellationToken cancellationToken = default);

    Task<CaseReadinessDto> EvaluateAndSyncStateAsync(
        ExamCase examCase,
        CancellationToken cancellationToken = default);
}
