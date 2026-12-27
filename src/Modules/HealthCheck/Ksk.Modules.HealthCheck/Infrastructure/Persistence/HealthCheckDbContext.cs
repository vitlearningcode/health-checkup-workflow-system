using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext for the Core HealthCheck module (<c>catalog</c>, <c>ksk</c>, and append-only <c>audit</c> writes).
/// Maintains zero cross-module navigation properties into <c>iam</c>, <c>billing</c>, or <c>diagnostics</c>.
/// </summary>
public sealed class HealthCheckDbContext(DbContextOptions<HealthCheckDbContext> options) : DbContext(options)
{
    public DbSet<ExamTemplateVersion> ExamTemplateVersions => Set<ExamTemplateVersion>();

    public DbSet<ClinicalParameterDef> ClinicalParameterDefs => Set<ClinicalParameterDef>();

    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();

    public DbSet<ServicePackageItem> ServicePackageItems => Set<ServicePackageItem>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<CorporateContract> CorporateContracts => Set<CorporateContract>();

    public DbSet<BatchImportJob> BatchImportJobs => Set<BatchImportJob>();

    public DbSet<BatchImportRow> BatchImportRows => Set<BatchImportRow>();

    public DbSet<ExamCase> ExamCases => Set<ExamCase>();

    public DbSet<VitalSign> VitalSigns => Set<VitalSign>();

    public DbSet<StationExecution> StationExecutions => Set<StationExecution>();

    public DbSet<ClinicalObservation> ClinicalObservations => Set<ClinicalObservation>();

    public DbSet<ConclusionVersion> ConclusionVersions => Set<ConclusionVersion>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HealthCheckDbContext).Assembly);
    }
}
