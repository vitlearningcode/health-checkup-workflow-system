using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs", "audit");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .UseIdentityAlwaysColumn();

        builder.Property(a => a.ActorUserId)
            .HasColumnName("actor_user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(a => a.ActorRoles)
            .HasColumnName("actor_roles")
            .HasColumnType("varchar(40)[]")
            .IsRequired();

        builder.Property(a => a.Action)
            .HasColumnName("action")
            .HasColumnType("varchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(a => a.EntitySchema)
            .HasColumnName("entity_schema")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(a => a.EntityName)
            .HasColumnName("entity_name")
            .HasColumnType("varchar(64)")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(a => a.EntityId)
            .HasColumnName("entity_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(a => a.Reason)
            .HasColumnName("reason")
            .HasColumnType("text");

        builder.Property(a => a.BeforeSnapshot)
            .HasColumnName("before_snapshot")
            .HasColumnType("jsonb");

        builder.Property(a => a.AfterSnapshot)
            .HasColumnName("after_snapshot")
            .HasColumnType("jsonb");

        builder.Property(a => a.TraceId)
            .HasColumnName("trace_id")
            .HasColumnType("varchar(64)")
            .HasMaxLength(64);

        builder.Property(a => a.IpAddress)
            .HasColumnName("ip_address")
            .HasColumnType("inet");

        builder.Property(a => a.OccurredAt)
            .HasColumnName("occurred_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(a => new { a.EntitySchema, a.EntityName, a.EntityId, a.OccurredAt })
            .HasDatabaseName("ix_audit_entity");

        builder.HasIndex(a => a.OccurredAt)
            .HasDatabaseName("ix_audit_occurred_at");
    }
}
