using System.Net;

namespace Ksk.Modules.HealthCheck.Domain.Audit.Entities;

/// <summary>
/// Maps to append-only compliance table <c>audit.audit_logs</c>.
/// </summary>
public sealed class AuditLog
{
    public long Id { get; set; }

    public Guid ActorUserId { get; set; }

    public string[] ActorRoles { get; set; } = [];

    public string Action { get; set; } = string.Empty;

    public string EntitySchema { get; set; } = string.Empty;

    public string EntityName { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public string? Reason { get; set; }

    public string? BeforeSnapshot { get; set; }

    public string? AfterSnapshot { get; set; }

    public string? TraceId { get; set; }

    public IPAddress? IpAddress { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
}
