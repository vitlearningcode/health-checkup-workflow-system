using Ksk.Modules.Iam.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Configurations;

internal sealed class PractitionerConfiguration : IEntityTypeConfiguration<Practitioner>
{
    public void Configure(EntityTypeBuilder<Practitioner> builder)
    {
        builder.ToTable("practitioners", "iam");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(p => p.UserAccountId)
            .HasColumnName("user_account_id")
            .HasColumnType("uuid");

        builder.Property(p => p.PractitionerCode)
            .HasColumnName("practitioner_code")
            .HasColumnType("varchar(32)")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(p => p.FullName)
            .HasColumnName("full_name")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.ProfessionalTitle)
            .HasColumnName("professional_title")
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(p => p.LicenseNumber)
            .HasColumnName("license_number")
            .HasColumnType("varchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(p => p.LicenseIssuedDate)
            .HasColumnName("license_issued_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(p => p.LicenseExpiryDate)
            .HasColumnName("license_expiry_date")
            .HasColumnType("date");

        builder.Property(p => p.CanConcludeKsk)
            .HasColumnName("can_conclude_ksk")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(p => p.SignatureImageUrl)
            .HasColumnName("signature_image_url")
            .HasColumnType("text");

        builder.Property(p => p.IsActive)
            .HasColumnName("is_active")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(p => p.UserAccountId)
            .IsUnique()
            .HasDatabaseName("practitioners_user_account_id_key");

        builder.HasIndex(p => p.PractitionerCode)
            .IsUnique()
            .HasDatabaseName("practitioners_practitioner_code_key");

        builder.HasIndex(p => p.LicenseNumber)
            .IsUnique()
            .HasDatabaseName("practitioners_license_number_key");

        builder.HasOne(p => p.UserAccount)
            .WithOne(u => u.Practitioner)
            .HasForeignKey<Practitioner>(p => p.UserAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
