using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class ServicePackageConfiguration : IEntityTypeConfiguration<ServicePackage>
{
    public void Configure(EntityTypeBuilder<ServicePackage> builder)
    {
        builder.ToTable("service_packages", "catalog");

        builder.HasKey(sp => sp.Id);

        builder.Property(sp => sp.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(sp => sp.PackageCode)
            .HasColumnName("package_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(sp => sp.PackageName)
            .HasColumnName("package_name")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(sp => sp.TemplateVersionId)
            .HasColumnName("template_version_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(sp => sp.PurposeType)
            .HasColumnName("purpose_type")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(sp => sp.ApplicableGender)
            .HasColumnName("applicable_gender")
            .HasColumnType("varchar(10)")
            .HasMaxLength(10)
            .HasDefaultValue(ApplicableGenders.All)
            .IsRequired();

        builder.Property(sp => sp.BasePrice)
            .HasColumnName("base_price")
            .HasColumnType("numeric(14,2)")
            .IsRequired();

        builder.Property(sp => sp.IsActive)
            .HasColumnName("is_active")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(sp => sp.PackageCode)
            .IsUnique()
            .HasDatabaseName("service_packages_package_code_key");

        builder.HasOne(sp => sp.TemplateVersion)
            .WithMany()
            .HasForeignKey(sp => sp.TemplateVersionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
