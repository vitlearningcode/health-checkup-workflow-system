using Ksk.Modules.Diagnostics.Domain;
using Ksk.Modules.Diagnostics.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.Diagnostics.Infrastructure.Persistence.Configurations;

internal sealed class DiagnosticOrderConfiguration : IEntityTypeConfiguration<DiagnosticOrder>
{
    public void Configure(EntityTypeBuilder<DiagnosticOrder> builder)
    {
        builder.ToTable("diagnostic_orders", "diagnostics");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(o => o.ExamCaseId)
            .HasColumnName("exam_case_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(o => o.OrderedFromStationId)
            .HasColumnName("ordered_from_station_id")
            .HasColumnType("uuid");

        builder.Property(o => o.DiagnosticServiceId)
            .HasColumnName("diagnostic_service_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(o => o.ServiceNameSnapshot)
            .HasColumnName("service_name_snapshot")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(o => o.PriceSnapshot)
            .HasColumnName("price_snapshot")
            .HasColumnType("numeric(14,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(o => o.UnitSnapshot)
            .HasColumnName("unit_snapshot")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30);

        builder.Property(o => o.RefRangeSnapshot)
            .HasColumnName("ref_range_snapshot")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150);

        builder.Property(o => o.OrderSource)
            .HasColumnName("order_source")
            .HasColumnType("varchar(25)")
            .HasMaxLength(25)
            .IsRequired();

        builder.Property(o => o.IsRequired)
            .HasColumnName("is_required")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(o => o.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DiagnosticOrderStatuses.Ordered)
            .IsRequired();

        builder.Property(o => o.ResultNumeric)
            .HasColumnName("result_numeric")
            .HasColumnType("numeric(12,4)");

        builder.Property(o => o.ResultText)
            .HasColumnName("result_text")
            .HasColumnType("text");

        builder.Property(o => o.ResultDetailsJson)
            .HasColumnName("result_details_json")
            .HasColumnType("jsonb");

        builder.Property(o => o.AbnormalFlag)
            .HasColumnName("abnormal_flag")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(DiagnosticAbnormalFlags.Normal)
            .IsRequired();

        builder.Property(o => o.AttachmentUrl)
            .HasColumnName("attachment_url")
            .HasColumnType("text");

        builder.Property(o => o.OrderedBy)
            .HasColumnName("ordered_by")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(o => o.OrderedAt)
            .HasColumnName("ordered_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(o => o.ResultedBy)
            .HasColumnName("resulted_by")
            .HasColumnType("uuid");

        builder.Property(o => o.ResultedAt)
            .HasColumnName("resulted_at")
            .HasColumnType("timestamptz");

        builder.Property(o => o.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(o => o.RowVersion)
            .HasColumnName("row_version")
            .HasColumnType("integer")
            .HasDefaultValue(1)
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasIndex(o => new { o.ExamCaseId, o.DiagnosticServiceId })
            .IsUnique()
            .HasFilter("status = 'ORDERED'")
            .HasDatabaseName("uq_diag_order_pending");

        builder.HasIndex(o => new { o.ExamCaseId, o.Status })
            .HasDatabaseName("ix_diag_orders_case");

        builder.HasIndex(o => o.OrderedFromStationId)
            .HasFilter("ordered_from_station_id IS NOT NULL")
            .HasDatabaseName("ix_diag_orders_station");

        builder.HasOne(o => o.DiagnosticService)
            .WithMany()
            .HasForeignKey(o => o.DiagnosticServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
