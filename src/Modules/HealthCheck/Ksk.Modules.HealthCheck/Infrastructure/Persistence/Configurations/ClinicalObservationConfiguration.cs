using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class ClinicalObservationConfiguration : IEntityTypeConfiguration<ClinicalObservation>
{
    public void Configure(EntityTypeBuilder<ClinicalObservation> builder)
    {
        builder.ToTable("clinical_observations", "ksk");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(o => o.StationExecutionId)
            .HasColumnName("station_execution_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(o => o.ParameterDefId)
            .HasColumnName("parameter_def_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(o => o.ValueNumeric)
            .HasColumnName("value_numeric")
            .HasColumnType("numeric(12,4)");

        builder.Property(o => o.ValueText)
            .HasColumnName("value_text")
            .HasColumnType("text");

        builder.Property(o => o.ValueBool)
            .HasColumnName("value_bool")
            .HasColumnType("boolean");

        builder.Property(o => o.ValueCode)
            .HasColumnName("value_code")
            .HasColumnType("varchar(64)")
            .HasMaxLength(64);

        builder.Property(o => o.AbnormalFlag)
            .HasColumnName("abnormal_flag")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(ClinicalAbnormalFlags.Normal)
            .IsRequired();

        builder.Property(o => o.Note)
            .HasColumnName("note")
            .HasColumnType("text");

        builder.Property(o => o.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(o => new { o.StationExecutionId, o.ParameterDefId })
            .IsUnique()
            .HasDatabaseName("uq_obs_station_param");

        builder.HasOne(o => o.StationExecution)
            .WithMany(s => s.Observations)
            .HasForeignKey(o => o.StationExecutionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.ParameterDef)
            .WithMany()
            .HasForeignKey(o => o.ParameterDefId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
