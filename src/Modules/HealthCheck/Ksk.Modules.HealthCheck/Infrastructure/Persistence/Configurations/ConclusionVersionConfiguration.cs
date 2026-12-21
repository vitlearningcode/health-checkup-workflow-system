using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class ConclusionVersionConfiguration : IEntityTypeConfiguration<ConclusionVersion>
{
    public void Configure(EntityTypeBuilder<ConclusionVersion> builder)
    {
        builder.ToTable("conclusion_versions", "ksk");

        builder.HasKey(cv => cv.Id);

        builder.Property(cv => cv.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(cv => cv.ExamCaseId)
            .HasColumnName("exam_case_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(cv => cv.VersionNo)
            .HasColumnName("version_no")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(cv => cv.IsCurrent)
            .HasColumnName("is_current")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(cv => cv.SupersedesId)
            .HasColumnName("supersedes_id")
            .HasColumnType("uuid");

        builder.Property(cv => cv.SuggestedClassification)
            .HasColumnName("suggested_classification")
            .HasColumnType("smallint");

        builder.Property(cv => cv.FinalClassification)
            .HasColumnName("final_classification")
            .HasColumnType("smallint");

        builder.Property(cv => cv.OverrideReason)
            .HasColumnName("override_reason")
            .HasColumnType("text");

        builder.Property(cv => cv.CurrentDiseasesSummary)
            .HasColumnName("current_diseases_summary")
            .HasColumnType("text");

        builder.Property(cv => cv.Recommendations)
            .HasColumnName("recommendations")
            .HasColumnType("text");

        builder.Property(cv => cv.StructuredConclusionJson)
            .HasColumnName("structured_conclusion_json")
            .HasColumnType("jsonb");

        builder.Property(cv => cv.AmendmentReason)
            .HasColumnName("amendment_reason")
            .HasColumnType("text");

        builder.Property(cv => cv.RuleEvaluationSnapshotJson)
            .HasColumnName("rule_evaluation_snapshot_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(cv => cv.ConcludedBy)
            .HasColumnName("concluded_by")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(cv => cv.ApprovedBy)
            .HasColumnName("approved_by")
            .HasColumnType("uuid");

        builder.Property(cv => cv.ConcludedAt)
            .HasColumnName("concluded_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(cv => new { cv.ExamCaseId, cv.VersionNo })
            .IsUnique()
            .HasDatabaseName("uq_conclusion_ver");

        builder.HasIndex(cv => new { cv.ExamCaseId, cv.Id })
            .IsUnique()
            .HasDatabaseName("uq_conclusion_case_id");

        builder.HasIndex(cv => cv.SupersedesId)
            .IsUnique()
            .HasDatabaseName("conclusion_versions_supersedes_id_key");

        builder.HasIndex(cv => cv.ExamCaseId)
            .IsUnique()
            .HasFilter("is_current = TRUE")
            .HasDatabaseName("uq_conclusion_single_current");

        builder.HasOne(cv => cv.ExamCase)
            .WithMany(ec => ec.ConclusionVersions)
            .HasForeignKey(cv => cv.ExamCaseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cv => cv.SupersedesVersion)
            .WithOne()
            .HasForeignKey<ConclusionVersion>(cv => new { cv.ExamCaseId, cv.SupersedesId })
            .HasPrincipalKey<ConclusionVersion>(cv => new { cv.ExamCaseId, cv.Id })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_conclusion_supersedes_same_case");
    }
}
