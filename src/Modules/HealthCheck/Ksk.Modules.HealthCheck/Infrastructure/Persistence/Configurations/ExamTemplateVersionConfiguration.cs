using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class ExamTemplateVersionConfiguration : IEntityTypeConfiguration<ExamTemplateVersion>
{
    public void Configure(EntityTypeBuilder<ExamTemplateVersion> builder)
    {
        builder.ToTable("exam_template_versions", "catalog");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(t => t.FormCode)
            .HasColumnName("form_code")
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(t => t.VersionNo)
            .HasColumnName("version_no")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(t => t.Title)
            .HasColumnName("title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(t => t.LegalBasis)
            .HasColumnName("legal_basis")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(t => t.MinAgeYears)
            .HasColumnName("min_age_years")
            .HasColumnType("smallint")
            .HasDefaultValue((short)0)
            .IsRequired();

        builder.Property(t => t.MaxAgeYears)
            .HasColumnName("max_age_years")
            .HasColumnType("smallint");

        builder.Property(t => t.ConclusionMode)
            .HasColumnName("conclusion_mode")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(t => t.EffectiveFrom)
            .HasColumnName("effective_from")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(t => t.EffectiveTo)
            .HasColumnName("effective_to")
            .HasColumnType("date");

        builder.Property(t => t.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(TemplateStatuses.Draft)
            .IsRequired();

        builder.HasIndex(t => new { t.FormCode, t.VersionNo })
            .IsUnique()
            .HasDatabaseName("uq_template_form_ver");

        builder.HasIndex(t => t.FormCode)
            .IsUnique()
            .HasFilter("status = 'ACTIVE'")
            .HasDatabaseName("uq_template_single_active");
    }
}
