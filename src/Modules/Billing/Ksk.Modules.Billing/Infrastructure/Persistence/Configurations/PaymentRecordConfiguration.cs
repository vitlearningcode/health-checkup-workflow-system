using Ksk.Modules.Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.Billing.Infrastructure.Persistence.Configurations;

internal sealed class PaymentRecordConfiguration : IEntityTypeConfiguration<PaymentRecord>
{
    public void Configure(EntityTypeBuilder<PaymentRecord> builder)
    {
        builder.ToTable("payment_records", "billing");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(p => p.ExamCaseId)
            .HasColumnName("exam_case_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(p => p.ReceiptCode)
            .HasColumnName("receipt_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(p => p.PaymentMethod)
            .HasColumnName("payment_method")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.Amount)
            .HasColumnName("amount")
            .HasColumnType("numeric(14,2)")
            .IsRequired();

        builder.Property(p => p.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.ConfirmedBy)
            .HasColumnName("confirmed_by")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(p => p.ConfirmedAt)
            .HasColumnName("confirmed_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(p => p.ReceiptCode)
            .IsUnique()
            .HasDatabaseName("payment_records_receipt_code_key");

        builder.HasIndex(p => p.ExamCaseId)
            .IsUnique()
            .HasFilter("status = 'CONFIRMED'")
            .HasDatabaseName("uq_billing_single_confirmed_case");
    }
}
