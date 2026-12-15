using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class ServicePackageItemConfiguration : IEntityTypeConfiguration<ServicePackageItem>
{
    public void Configure(EntityTypeBuilder<ServicePackageItem> builder)
    {
        builder.ToTable("service_package_items", "catalog");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(i => i.ServicePackageId)
            .HasColumnName("service_package_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(i => i.ItemType)
            .HasColumnName("item_type")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(i => i.SpecialtyId)
            .HasColumnName("specialty_id")
            .HasColumnType("uuid");

        builder.Property(i => i.DiagnosticServiceId)
            .HasColumnName("diagnostic_service_id")
            .HasColumnType("uuid");

        builder.Property(i => i.IsRequired)
            .HasColumnName("is_required")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(i => i.AllowExemption)
            .HasColumnName("allow_exemption")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(i => i.ApplicableGender)
            .HasColumnName("applicable_gender")
            .HasColumnType("varchar(10)")
            .HasMaxLength(10)
            .HasDefaultValue(ApplicableGenders.All)
            .IsRequired();

        builder.Property(i => i.ItemPriceSnapshot)
            .HasColumnName("item_price_snapshot")
            .HasColumnType("numeric(14,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.HasIndex(i => new { i.ServicePackageId, i.SpecialtyId })
            .IsUnique()
            .HasFilter("specialty_id IS NOT NULL")
            .HasDatabaseName("uq_pkg_item_specialty");

        builder.HasIndex(i => new { i.ServicePackageId, i.DiagnosticServiceId })
            .IsUnique()
            .HasFilter("diagnostic_service_id IS NOT NULL")
            .HasDatabaseName("uq_pkg_item_diag");

        builder.HasOne(i => i.ServicePackage)
            .WithMany(sp => sp.Items)
            .HasForeignKey(i => i.ServicePackageId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
