using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class ExamCaseConfiguration : IEntityTypeConfiguration<ExamCase>
{
    public void Configure(EntityTypeBuilder<ExamCase> builder)
    {
        builder.ToTable("exam_cases", "ksk");

        builder.HasKey(ec => ec.Id);

        builder.Property(ec => ec.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(ec => ec.CaseCode)
            .HasColumnName("case_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(ec => ec.PatientId)
            .HasColumnName("patient_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(ec => ec.PatientSnapshotJson)
            .HasColumnName("patient_snapshot_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(ec => ec.GuardianSnapshotJson)
            .HasColumnName("guardian_snapshot_json")
            .HasColumnType("jsonb");

        builder.Property(ec => ec.PortraitImageUrl)
            .HasColumnName("portrait_image_url")
            .HasColumnType("text");

        builder.Property(ec => ec.TemplateVersionId)
            .HasColumnName("template_version_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(ec => ec.ServicePackageId)
            .HasColumnName("service_package_id")
            .HasColumnType("uuid");

        builder.Property(ec => ec.CorporateContractId)
            .HasColumnName("corporate_contract_id")
            .HasColumnType("uuid");

        builder.Property(ec => ec.ExamMode)
            .HasColumnName("exam_mode")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(ec => ec.PurposeType)
            .HasColumnName("purpose_type")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(ec => ec.RequiresVitals)
            .HasColumnName("requires_vitals")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(ec => ec.SubjectCategory)
            .HasColumnName("subject_category")
            .HasColumnType("varchar(80)")
            .HasMaxLength(80);

        builder.Property(ec => ec.PaymentSource)
            .HasColumnName("payment_source")
            .HasColumnType("varchar(80)")
            .HasMaxLength(80);

        builder.Property(ec => ec.ExamReason)
            .HasColumnName("exam_reason")
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.Property(ec => ec.MedicalHistoryJson)
            .HasColumnName("medical_history_json")
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'{}'::jsonb")
            .IsRequired();

        builder.Property(ec => ec.HistoryDeclaredAt)
            .HasColumnName("history_declared_at")
            .HasColumnType("timestamptz");

        builder.Property(ec => ec.ConsentAccepted)
            .HasColumnName("consent_accepted")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(ec => ec.PackagePriceSnapshot)
            .HasColumnName("package_price_snapshot")
            .HasColumnType("numeric(14,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(ec => ec.BillingStatus)
            .HasColumnName("billing_status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(ec => ec.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(ec => ec.CancelReason)
            .HasColumnName("cancel_reason")
            .HasColumnType("text");

        builder.Property(ec => ec.PendingAmendmentReason)
            .HasColumnName("pending_amendment_reason")
            .HasColumnType("text");

        builder.Property(ec => ec.AmendmentOpenedBy)
            .HasColumnName("amendment_opened_by")
            .HasColumnType("uuid");

        builder.Property(ec => ec.AmendmentOpenedAt)
            .HasColumnName("amendment_opened_at")
            .HasColumnType("timestamptz");

        builder.Property(ec => ec.AmendmentHasChanges)
            .HasColumnName("amendment_has_changes")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(ec => ec.RegisteredBy)
            .HasColumnName("registered_by")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(ec => ec.RegisteredAt)
            .HasColumnName("registered_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(ec => ec.ConcludedAt)
            .HasColumnName("concluded_at")
            .HasColumnType("timestamptz");

        builder.Property(ec => ec.ValidUntilDate)
            .HasColumnName("valid_until_date")
            .HasColumnType("date");

        builder.Property(ec => ec.RowVersion)
            .HasColumnName("row_version")
            .HasColumnType("integer")
            .HasDefaultValue(1)
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasIndex(ec => ec.CaseCode)
            .IsUnique()
            .HasDatabaseName("exam_cases_case_code_key");

        builder.HasIndex(ec => new { ec.PatientId, ec.PurposeType })
            .IsUnique()
            .HasFilter("status IN ('REGISTERED', 'IN_PROGRESS', 'READY_FOR_CONCLUSION')")
            .HasDatabaseName("uq_exam_cases_open_per_patient_purpose");

        builder.HasIndex(ec => new { ec.CorporateContractId, ec.PatientId })
            .IsUnique()
            .HasFilter("corporate_contract_id IS NOT NULL AND status <> 'CANCELLED'")
            .HasDatabaseName("uq_exam_cases_patient_per_contract");

        builder.HasIndex(ec => new { ec.Status, ec.RegisteredAt })
            .HasDatabaseName("ix_exam_cases_status_date");

        builder.HasIndex(ec => ec.CorporateContractId)
            .HasFilter("corporate_contract_id IS NOT NULL")
            .HasDatabaseName("ix_exam_cases_contract");

        builder.HasOne(ec => ec.Patient)
            .WithMany()
            .HasForeignKey(ec => ec.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ec => ec.TemplateVersion)
            .WithMany()
            .HasForeignKey(ec => ec.TemplateVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ec => ec.ServicePackage)
            .WithMany()
            .HasForeignKey(ec => ec.ServicePackageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ec => ec.CorporateContract)
            .WithMany()
            .HasForeignKey(ec => ec.CorporateContractId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
