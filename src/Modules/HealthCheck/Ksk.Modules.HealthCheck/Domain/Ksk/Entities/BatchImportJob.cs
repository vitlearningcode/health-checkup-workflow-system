using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.batch_import_jobs</c>.
/// Keeps <see cref="UploadedBy"/> as a scalar <see cref="Guid"/> (zero EF Core FK to <c>iam</c>).
/// </summary>
public sealed class BatchImportJob
{
    public Guid Id { get; set; }

    public Guid CorporateContractId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileHashSha256 { get; set; } = string.Empty;

    public int TotalRows { get; set; }

    public int ValidRows { get; set; }

    public int InvalidRows { get; set; }

    public int SkippedRows { get; set; }

    public int ImportedRows { get; set; }

    public string Status { get; set; } = BatchImportJobStatuses.Uploaded;

    public Guid UploadedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public CorporateContract CorporateContract { get; set; } = null!;

    public ICollection<BatchImportRow> Rows { get; set; } = new List<BatchImportRow>();

    public Result Cancel()
    {
        if (Status == BatchImportJobStatuses.Cancelled)
        {
            return Error.Conflict(
                "BatchImport.AlreadyCancelled",
                "Lô import Excel này đã được hủy trước đó.");
        }

        if (Status != BatchImportJobStatuses.Validated)
        {
            return Error.Unprocessable(
                "BatchImport.CannotCancel",
                $"Chỉ cho phép hủy lô import đang ở trạng thái VALIDATED (trạng thái hiện tại: '{Status}').");
        }

        Status = BatchImportJobStatuses.Cancelled;
        return Result.Success();
    }
}
