using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("patients", "ksk");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(p => p.CitizenIdType)
            .HasColumnName("citizen_id_type")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(CitizenIdTypes.Cccd)
            .IsRequired();

        builder.Property(p => p.NationalityCode)
            .HasColumnName("nationality_code")
            .HasColumnType("char(2)")
            .HasMaxLength(2)
            .HasDefaultValue("VN")
            .IsRequired();

        builder.Property(p => p.CitizenId)
            .HasColumnName("citizen_id")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.CitizenIdIssuedDate)
            .HasColumnName("citizen_id_issued_date")
            .HasColumnType("date");

        builder.Property(p => p.CitizenIdIssuedPlace)
            .HasColumnName("citizen_id_issued_place")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150);

        builder.Property(p => p.FullName)
            .HasColumnName("full_name")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.DateOfBirth)
            .HasColumnName("date_of_birth")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(p => p.Gender)
            .HasColumnName("gender")
            .HasColumnType("varchar(10)")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(p => p.Ethnicity)
            .HasColumnName("ethnicity")
            .HasColumnType("varchar(50)")
            .HasMaxLength(50);

        builder.Property(p => p.BloodType)
            .HasColumnName("blood_type")
            .HasColumnType("varchar(10)")
            .HasMaxLength(10);

        builder.Property(p => p.PhoneNumber)
            .HasColumnName("phone_number")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20);

        builder.Property(p => p.CurrentProvince)
            .HasColumnName("current_province")
            .HasColumnType("varchar(100)")
            .HasMaxLength(100);

        builder.Property(p => p.CurrentWard)
            .HasColumnName("current_ward")
            .HasColumnType("varchar(100)")
            .HasMaxLength(100);

        builder.Property(p => p.CurrentStreetAddress)
            .HasColumnName("current_street_address")
            .HasColumnType("varchar(255)")
            .HasMaxLength(255);

        builder.Property(p => p.Occupation)
            .HasColumnName("occupation")
            .HasColumnType("varchar(120)")
            .HasMaxLength(120);

        builder.Property(p => p.WorkplaceName)
            .HasColumnName("workplace_name")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200);

        builder.Property(p => p.LatestPortraitUrl)
            .HasColumnName("latest_portrait_url")
            .HasColumnType("text");

        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(p => new { p.CitizenIdType, p.NationalityCode, p.CitizenId })
            .IsUnique()
            .HasDatabaseName("uq_patient_identity");
    }
}
