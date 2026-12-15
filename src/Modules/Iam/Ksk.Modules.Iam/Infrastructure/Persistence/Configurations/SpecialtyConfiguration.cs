using Ksk.Modules.Iam.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Configurations;

internal sealed class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        builder.ToTable("specialties", "iam");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(s => s.ParentSpecialtyId)
            .HasColumnName("parent_specialty_id")
            .HasColumnType("uuid");

        builder.Property(s => s.Code)
            .HasColumnName("code")
            .HasColumnType("varchar(32)")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(s => s.Name)
            .HasColumnName("name")
            .HasColumnType("varchar(120)")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(s => s.IsLeaf)
            .HasColumnName("is_leaf")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(s => s.DefaultPrice)
            .HasColumnName("default_price")
            .HasColumnType("numeric(14,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(s => s.DisplayOrder)
            .HasColumnName("display_order")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(s => s.IsActive)
            .HasColumnName("is_active")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(s => s.Code)
            .IsUnique()
            .HasDatabaseName("specialties_code_key");

        builder.HasOne(s => s.ParentSpecialty)
            .WithMany(s => s.ChildSpecialties)
            .HasForeignKey(s => s.ParentSpecialtyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
