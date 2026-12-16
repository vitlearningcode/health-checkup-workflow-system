using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class StationExecutionConfiguration : IEntityTypeConfiguration<StationExecution>
{
    public void Configure(EntityTypeBuilder<StationExecution> builder)
    {
        builder.ToTable("station_executions", "ksk");

        builder.HasKey(se => se.Id);

        builder.Property(se => se.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(se => se.ExamCaseId)
            .HasColumnName("exam_case_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(se => se.SpecialtyId)
            .HasColumnName("specialty_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(se => se.OrderSource)
            .HasColumnName("order_source")
            .HasColumnType("varchar(25)")
            .HasMaxLength(25)
            .HasDefaultValue(StationOrderSources.PackageMandatory)
            .IsRequired();

        builder.Property(se => se.PriceSnapshot)
            .HasColumnName("price_snapshot")
            .HasColumnType("numeric(14,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(se => se.IsRequired)
            .HasColumnName("is_required")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(se => se.AllowExemption)
            .HasColumnName("allow_exemption")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(se => se.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(StationStatuses.Pending)
            .IsRequired();

        builder.Property(se => se.ExemptionReason)
            .HasColumnName("exemption_reason")
            .HasColumnType("text");

        builder.Property(se => se.SpecialtyConclusion)
            .HasColumnName("specialty_conclusion")
            .HasColumnType("text");

        builder.Property(se => se.SpecialtyClassification)
            .HasColumnName("specialty_classification")
            .HasColumnType("smallint");

        builder.Property(se => se.HasAbnormalFinding)
            .HasColumnName("has_abnormal_finding")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(se => se.OrderedBy)
            .HasColumnName("ordered_by")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(se => se.OrderedAt)
            .HasColumnName("ordered_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(se => se.PractitionerId)
            .HasColumnName("practitioner_id")
            .HasColumnType("uuid");

        builder.Property(se => se.StartedAt)
            .HasColumnName("started_at")
            .HasColumnType("timestamptz");

        builder.Property(se => se.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamptz");

        builder.Property(se => se.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(se => se.RowVersion)
            .HasColumnName("row_version")
            .HasColumnType("integer")
            .HasDefaultValue(1)
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasIndex(se => new { se.ExamCaseId, se.SpecialtyId })
            .IsUnique()
            .HasDatabaseName("uq_station_case_specialty");

        builder.HasIndex(se => new { se.SpecialtyId, se.Status })
            .HasDatabaseName("ix_stations_specialty_queue");

        builder.HasOne(se => se.ExamCase)
            .WithMany(ec => ec.Stations)
            .HasForeignKey(se => se.ExamCaseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
