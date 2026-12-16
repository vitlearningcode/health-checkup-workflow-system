using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class BatchImportJobConfiguration : IEntityTypeConfiguration<BatchImportJob>
{
    public void Configure(EntityTypeBuilder<BatchImportJob> builder)
    {
        builder.ToTable("batch_import_jobs", "ksk");

        builder.HasKey(j => j.Id);

        builder.Property(j => j.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(j => j.CorporateContractId)
            .HasColumnName("corporate_contract_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(j => j.FileName)
            .HasColumnName("file_name")
            .HasColumnType("varchar(255)")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(j => j.FileHashSha256)
            .HasColumnName("file_hash_sha256")
            .HasColumnType("varchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(j => j.TotalRows)
            .HasColumnName("total_rows")
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(j => j.ValidRows)
            .HasColumnName("valid_rows")
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(j => j.InvalidRows)
            .HasColumnName("invalid_rows")
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(j => j.SkippedRows)
            .HasColumnName("skipped_rows")
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(j => j.ImportedRows)
            .HasColumnName("imported_rows")
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(j => j.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(j => j.UploadedBy)
            .HasColumnName("uploaded_by")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(j => j.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(j => new { j.CorporateContractId, j.FileHashSha256 })
            .IsUnique()
            .HasFilter("status NOT IN ('FAILED', 'CANCELLED')")
            .HasDatabaseName("uq_batch_file_idempotency");

        builder.HasOne(j => j.CorporateContract)
            .WithMany()
            .HasForeignKey(j => j.CorporateContractId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
