using Ksk.Modules.Diagnostics.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext scoped exclusively to the <c>diagnostics</c> schema (0 Cross-Schema FK).
/// </summary>
public sealed class DiagnosticsDbContext(DbContextOptions<DiagnosticsDbContext> options) : DbContext(options)
{
    public DbSet<DiagnosticService> DiagnosticServices => Set<DiagnosticService>();

    public DbSet<DiagnosticOrder> DiagnosticOrders => Set<DiagnosticOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("diagnostics");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiagnosticsDbContext).Assembly);
    }
}
