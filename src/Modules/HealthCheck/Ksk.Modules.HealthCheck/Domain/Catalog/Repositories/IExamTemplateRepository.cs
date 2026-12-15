using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;

public interface IExamTemplateRepository
{
    Task<IReadOnlyList<(ExamTemplateVersion Template, int ParameterCount)>> ListWithParameterCountsAsync(
        string? formCode,
        string? status,
        CancellationToken cancellationToken = default);

    Task<ExamTemplateVersion?> GetByIdWithParametersAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ExamTemplateVersion?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByFormCodeAndVersionAsync(
        string formCode,
        short versionNo,
        CancellationToken cancellationToken = default);

    Task<short> GetMaxVersionNoAsync(
        string formCode,
        CancellationToken cancellationToken = default);

    Task<ExamTemplateVersion?> GetActiveByFormCodeAsync(
        string formCode,
        CancellationToken cancellationToken = default);

    Task<ClinicalParameterDef?> GetParameterByIdAsync(
        Guid templateVersionId,
        Guid parameterId,
        CancellationToken cancellationToken = default);

    Task<bool> ParamCodeExistsAsync(
        Guid templateVersionId,
        string paramCode,
        Guid? excludeParameterId = null,
        CancellationToken cancellationToken = default);

    void Add(ExamTemplateVersion template);

    void AddParameter(ClinicalParameterDef parameter);

    void RemoveParameter(ClinicalParameterDef parameter);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
