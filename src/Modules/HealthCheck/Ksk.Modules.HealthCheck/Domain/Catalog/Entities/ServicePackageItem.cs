namespace Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

/// <summary>
/// Maps to <c>catalog.service_package_items</c>.
/// Keeps <see cref="SpecialtyId"/> and <see cref="DiagnosticServiceId"/> strictly as scalar <see cref="Guid"/> keys
/// with zero cross-schema navigation properties into <c>iam</c> or <c>diagnostics</c>.
/// </summary>
public sealed class ServicePackageItem
{
    public Guid Id { get; set; }

    public Guid ServicePackageId { get; set; }

    public string ItemType { get; set; } = string.Empty;

    public Guid? SpecialtyId { get; set; }

    public Guid? DiagnosticServiceId { get; set; }

    public bool IsRequired { get; set; } = true;

    public bool AllowExemption { get; set; }

    public string ApplicableGender { get; set; } = ApplicableGenders.All;

    public decimal ItemPriceSnapshot { get; set; }

    public ServicePackage ServicePackage { get; set; } = null!;
}
