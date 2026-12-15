using Ksk.Modules.Iam.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.Iam.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext scoped exclusively to the <c>iam</c> schema.
/// </summary>
public sealed class IamDbContext(DbContextOptions<IamDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<Practitioner> Practitioners => Set<Practitioner>();

    public DbSet<Specialty> Specialties => Set<Specialty>();

    public DbSet<PractitionerSpecialty> PractitionerSpecialties => Set<PractitionerSpecialty>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("iam");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IamDbContext).Assembly);
    }
}
