namespace Ksk.Modules.HealthCheck.Domain.Catalog.Entities;

/// <summary>
/// Maps to <c>catalog.service_packages</c>.
/// </summary>
public sealed class ServicePackage
{
    public Guid Id { get; set; }

    public string PackageCode { get; set; } = string.Empty;

    public string PackageName { get; set; } = string.Empty;

    public Guid TemplateVersionId { get; set; }

    public string PurposeType { get; set; } = string.Empty;

    public string ApplicableGender { get; set; } = ApplicableGenders.All;

    public decimal BasePrice { get; set; }

    public bool IsActive { get; set; } = true;

    public ExamTemplateVersion TemplateVersion { get; set; } = null!;

    public ICollection<ServicePackageItem> Items { get; set; } = new List<ServicePackageItem>();
}
