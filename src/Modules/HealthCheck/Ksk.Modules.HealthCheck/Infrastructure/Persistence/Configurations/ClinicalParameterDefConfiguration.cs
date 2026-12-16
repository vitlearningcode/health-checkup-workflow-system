using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class ClinicalParameterDefConfiguration : IEntityTypeConfiguration<ClinicalParameterDef>
{
    public void Configure(EntityTypeBuilder<ClinicalParameterDef> builder)
    {
        builder.ToTable("clinical_parameter_defs", "catalog");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(p => p.TemplateVersionId)
            .HasColumnName("template_version_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(p => p.SpecialtyId)
            .HasColumnName("specialty_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(p => p.ParamCode)
            .HasColumnName("param_code")
            .HasColumnType("varchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(p => p.ParamName)
            .HasColumnName("param_name")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.SubGroup)
            .HasColumnName("sub_group")
            .HasColumnType("varchar(100)")
            .HasMaxLength(100);

        builder.Property(p => p.DataType)
            .HasColumnName("data_type")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.Unit)
            .HasColumnName("unit")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30);

        builder.Property(p => p.EnumOptionsJson)
            .HasColumnName("enum_options_json")
            .HasColumnType("jsonb");

        builder.Property(p => p.ValidMin)
            .HasColumnName("valid_min")
            .HasColumnType("numeric(12,4)");

        builder.Property(p => p.ValidMax)
            .HasColumnName("valid_max")
            .HasColumnType("numeric(12,4)");

        builder.Property(p => p.NormalMinMale)
            .HasColumnName("normal_min_male")
            .HasColumnType("numeric(12,4)");

        builder.Property(p => p.NormalMaxMale)
            .HasColumnName("normal_max_male")
            .HasColumnType("numeric(12,4)");

        builder.Property(p => p.NormalMinFemale)
            .HasColumnName("normal_min_female")
            .HasColumnType("numeric(12,4)");

        builder.Property(p => p.NormalMaxFemale)
            .HasColumnName("normal_max_female")
            .HasColumnType("numeric(12,4)");

        builder.Property(p => p.IsRequired)
            .HasColumnName("is_required")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(p => p.ApplicableGender)
            .HasColumnName("applicable_gender")
            .HasColumnType("varchar(10)")
            .HasMaxLength(10)
            .HasDefaultValue(ApplicableGenders.All)
            .IsRequired();

        builder.Property(p => p.DisplayOrder)
            .HasColumnName("display_order")
            .HasColumnType("smallint")
            .IsRequired();

        builder.HasIndex(p => new { p.TemplateVersionId, p.ParamCode })
            .IsUnique()
            .HasDatabaseName("uq_param_def");

        builder.HasOne(p => p.TemplateVersion)
            .WithMany(t => t.Parameters)
            .HasForeignKey(p => p.TemplateVersionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
