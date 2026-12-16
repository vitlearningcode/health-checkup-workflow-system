using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class CorporateContractConfiguration : IEntityTypeConfiguration<CorporateContract>
{
    public void Configure(EntityTypeBuilder<CorporateContract> builder)
    {
        builder.ToTable("corporate_contracts", "ksk");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(c => c.ContractCode)
            .HasColumnName("contract_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(c => c.CompanyName)
            .HasColumnName("company_name")
            .HasColumnType("varchar(250)")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(c => c.TaxCode)
            .HasColumnName("tax_code")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.ContactPerson)
            .HasColumnName("contact_person")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(c => c.ContactPhone)
            .HasColumnName("contact_phone")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.DefaultPackageMaleId)
            .HasColumnName("default_package_male_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(c => c.DefaultPackageFemaleId)
            .HasColumnName("default_package_female_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(c => c.ExpectedHeadcount)
            .HasColumnName("expected_headcount")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(c => c.StartDate)
            .HasColumnName("start_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(c => c.EndDate)
            .HasColumnName("end_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(c => c.Status)
            .HasColumnName("status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .HasDefaultValue(CorporateContractStatuses.Draft)
            .IsRequired();

        builder.Property(c => c.RowVersion)
            .HasColumnName("row_version")
            .HasColumnType("integer")
            .HasDefaultValue(1)
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(c => c.ContractCode)
            .IsUnique()
            .HasDatabaseName("corporate_contracts_contract_code_key");

        builder.HasOne(c => c.DefaultPackageMale)
            .WithMany()
            .HasForeignKey(c => c.DefaultPackageMaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.DefaultPackageFemale)
            .WithMany()
            .HasForeignKey(c => c.DefaultPackageFemaleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
