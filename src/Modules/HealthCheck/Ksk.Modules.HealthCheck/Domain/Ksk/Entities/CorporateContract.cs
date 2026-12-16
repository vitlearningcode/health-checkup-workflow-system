using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.corporate_contracts</c>.
/// </summary>
public sealed class CorporateContract
{
    public Guid Id { get; set; }

    public string ContractCode { get; set; } = string.Empty;

    public string CompanyName { get; set; } = string.Empty;

    public string TaxCode { get; set; } = string.Empty;

    public string ContactPerson { get; set; } = string.Empty;

    public string ContactPhone { get; set; } = string.Empty;

    public Guid DefaultPackageMaleId { get; set; }

    public Guid DefaultPackageFemaleId { get; set; }

    public int ExpectedHeadcount { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string Status { get; set; } = CorporateContractStatuses.Draft;

    public int RowVersion { get; set; } = 1;

    public DateTimeOffset CreatedAt { get; set; }

    public ServicePackage DefaultPackageMale { get; set; } = null!;

    public ServicePackage DefaultPackageFemale { get; set; } = null!;
}
