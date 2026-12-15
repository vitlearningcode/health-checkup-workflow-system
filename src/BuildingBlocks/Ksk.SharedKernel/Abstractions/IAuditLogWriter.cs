using System.Net;

namespace Ksk.SharedKernel.Abstractions;

/// <summary>
/// Immutable audit entry matching the structure of <c>audit.audit_logs</c>.
/// </summary>
public sealed record AuditLogEntry(
    string Action,
    string EntitySchema,
    string EntityName,
    Guid EntityId,
    string? Reason,
    string? BeforeSnapshot,
    string? AfterSnapshot,
    Guid? ActorUserId = null,
    IReadOnlyList<string>? ActorRoles = null,
    string? TraceId = null,
    IPAddress? IpAddress = null);

/// <summary>
/// Writes append-only compliance records to <c>audit.audit_logs</c>.
/// </summary>
public interface IAuditLogWriter
{
    Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default);
}
