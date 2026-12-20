using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class VitalSignConfiguration : IEntityTypeConfiguration<VitalSign>
{
    public void Configure(EntityTypeBuilder<VitalSign> builder)
    {
        builder.ToTable("vital_signs", "ksk");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(v => v.ExamCaseId)
            .HasColumnName("exam_case_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(v => v.HeightCm)
            .HasColumnName("height_cm")
            .HasColumnType("numeric(5,1)");

        builder.Property(v => v.WeightKg)
            .HasColumnName("weight_kg")
            .HasColumnType("numeric(5,1)");

        var bmiProperty = builder.Property(v => v.Bmi)
            .HasColumnName("bmi")
            .HasColumnType("numeric(6,1)")
            .HasComputedColumnSql(
                "CASE WHEN height_cm IS NOT NULL AND weight_kg IS NOT NULL THEN ROUND((weight_kg / ((height_cm / 100.0) * (height_cm / 100.0)))::numeric, 1) ELSE NULL END",
                stored: true)
            .ValueGeneratedOnAddOrUpdate();
        bmiProperty.Metadata.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
        bmiProperty.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(v => v.PulseRate)
            .HasColumnName("pulse_rate")
            .HasColumnType("smallint");

        builder.Property(v => v.SystolicBp)
            .HasColumnName("systolic_bp")
            .HasColumnType("smallint");

        builder.Property(v => v.DiastolicBp)
            .HasColumnName("diastolic_bp")
            .HasColumnType("smallint");

        builder.Property(v => v.RespiratoryRate)
            .HasColumnName("respiratory_rate")
            .HasColumnType("smallint");

        builder.Property(v => v.TemperatureC)
            .HasColumnName("temperature_c")
            .HasColumnType("numeric(4,1)");

        builder.Property(v => v.PhysicalClassification)
            .HasColumnName("physical_classification")
            .HasColumnType("smallint");

        builder.Property(v => v.ExtraMetricsJson)
            .HasColumnName("extra_metrics_json")
            .HasColumnType("jsonb");

        builder.Property(v => v.RecordedBy)
            .HasColumnName("recorded_by")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(v => v.RecordedAt)
            .HasColumnName("recorded_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(v => v.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(v => v.RowVersion)
            .HasColumnName("row_version")
            .HasColumnType("integer")
            .HasDefaultValue(1)
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasIndex(v => v.ExamCaseId)
            .IsUnique()
            .HasDatabaseName("vital_signs_exam_case_id_key");

        builder.HasOne(v => v.ExamCase)
            .WithOne(ec => ec.VitalSign)
            .HasForeignKey<VitalSign>(v => v.ExamCaseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
