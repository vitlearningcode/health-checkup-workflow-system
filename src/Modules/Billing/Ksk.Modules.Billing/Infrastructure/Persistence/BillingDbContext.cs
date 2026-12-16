using Ksk.Modules.Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Billing.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext scoped exclusively to the <c>billing</c> schema (0 Cross-Schema FK).
/// </summary>
public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options) : DbContext(options)
{
    public DbSet<PaymentRecord> PaymentRecords => Set<PaymentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("billing");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingDbContext).Assembly);
    }
}
