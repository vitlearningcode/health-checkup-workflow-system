using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class BatchImportRowConfiguration : IEntityTypeConfiguration<BatchImportRow>
{
    public void Configure(EntityTypeBuilder<BatchImportRow> builder)
    {
        builder.ToTable("batch_import_rows", "ksk");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(r => r.BatchJobId)
            .HasColumnName("batch_job_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(r => r.RowNumber)
            .HasColumnName("row_number")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(r => r.RawPayloadJson)
            .HasColumnName("raw_payload_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(r => r.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.ValidationErrorsJson)
            .HasColumnName("validation_errors_json")
            .HasColumnType("jsonb");

        builder.Property(r => r.CreatedExamCaseId)
            .HasColumnName("created_exam_case_id")
            .HasColumnType("uuid");

        builder.HasIndex(r => new { r.BatchJobId, r.RowNumber })
            .IsUnique()
            .HasDatabaseName("uq_batch_row_no");

        builder.HasIndex(r => r.CreatedExamCaseId)
            .IsUnique()
            .HasDatabaseName("batch_import_rows_created_exam_case_id_key");

        builder.HasOne(r => r.BatchJob)
            .WithMany(j => j.Rows)
            .HasForeignKey(r => r.BatchJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.CreatedExamCase)
            .WithMany()
            .HasForeignKey(r => r.CreatedExamCaseId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
