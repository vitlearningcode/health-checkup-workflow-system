namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.batch_import_rows</c>.
/// </summary>
public sealed class BatchImportRow
{
    public Guid Id { get; set; }

    public Guid BatchJobId { get; set; }

    public int RowNumber { get; set; }

    public string RawPayloadJson { get; set; } = "{}";

    public string Status { get; set; } = BatchImportRowStatuses.Valid;

    public string? ValidationErrorsJson { get; set; }

    public Guid? CreatedExamCaseId { get; set; }

    public BatchImportJob BatchJob { get; set; } = null!;

    public ExamCase? CreatedExamCase { get; set; }
}
