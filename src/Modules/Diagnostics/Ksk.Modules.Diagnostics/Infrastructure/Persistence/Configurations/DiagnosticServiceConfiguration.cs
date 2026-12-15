using Ksk.Modules.Diagnostics.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence.Configurations;

internal sealed class DiagnosticServiceConfiguration : IEntityTypeConfiguration<DiagnosticService>
{
    public void Configure(EntityTypeBuilder<DiagnosticService> builder)
    {
        builder.ToTable("diagnostic_services", "diagnostics");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(d => d.ServiceCode)
            .HasColumnName("service_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(d => d.ServiceName)
            .HasColumnName("service_name")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(d => d.Category)
            .HasColumnName("category")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.ResultDataType)
            .HasColumnName("result_data_type")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.Unit)
            .HasColumnName("unit")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30);

        builder.Property(d => d.RefMinMale)
            .HasColumnName("ref_min_male")
            .HasColumnType("numeric(12,4)");

        builder.Property(d => d.RefMaxMale)
            .HasColumnName("ref_max_male")
            .HasColumnType("numeric(12,4)");

        builder.Property(d => d.RefMinFemale)
            .HasColumnName("ref_min_female")
            .HasColumnType("numeric(12,4)");

        builder.Property(d => d.RefMaxFemale)
            .HasColumnName("ref_max_female")
            .HasColumnType("numeric(12,4)");

        builder.Property(d => d.RefTextNormal)
            .HasColumnName("ref_text_normal")
            .HasColumnType("varchar(120)")
            .HasMaxLength(120);

        builder.Property(d => d.DefaultPrice)
            .HasColumnName("default_price")
            .HasColumnType("numeric(14,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(d => d.IsActive)
            .HasColumnName("is_active")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(d => d.ServiceCode)
            .IsUnique()
            .HasDatabaseName("diagnostic_services_service_code_key");
    }
}
