using Ksk.Modules.Iam.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.Iam.Infrastructure.Persistence.Configurations;

internal sealed class PractitionerSpecialtyConfiguration : IEntityTypeConfiguration<PractitionerSpecialty>
{
    public void Configure(EntityTypeBuilder<PractitionerSpecialty> builder)
    {
        builder.ToTable("practitioner_specialties", "iam");

        builder.HasKey(ps => ps.Id);

        builder.Property(ps => ps.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(ps => ps.PractitionerId)
            .HasColumnName("practitioner_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(ps => ps.SpecialtyId)
            .HasColumnName("specialty_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(ps => ps.AssignmentDecisionNo)
            .HasColumnName("assignment_decision_no")
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(ps => ps.EffectiveFrom)
            .HasColumnName("effective_from")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(ps => ps.EffectiveTo)
            .HasColumnName("effective_to")
            .HasColumnType("date");

        builder.Property(ps => ps.IsActive)
            .HasColumnName("is_active")
            .HasColumnType("boolean")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(ps => new { ps.PractitionerId, ps.SpecialtyId, ps.EffectiveFrom })
            .IsUnique()
            .HasDatabaseName("uq_practitioner_specialty_period");

        builder.HasOne(ps => ps.Practitioner)
            .WithMany(p => p.PractitionerSpecialties)
            .HasForeignKey(ps => ps.PractitionerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ps => ps.Specialty)
            .WithMany()
            .HasForeignKey(ps => ps.SpecialtyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
