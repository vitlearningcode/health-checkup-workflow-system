using System.Net;
using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence;

/// <summary>
/// Strictly append-only (<c>INSERT</c>) EF Core implementation of <see cref="IAuditLogWriter"/>
/// honoring <c>trg_audit_immutable_row</c> on <c>audit.audit_logs</c>.
/// </summary>
public sealed class EfAuditLogWriter(
    HealthCheckDbContext dbContext,
    ICurrentUser currentUser,
    IClock clock) : IAuditLogWriter
{
    public async Task WriteAsync(
        AuditLogEntry entry,
        CancellationToken cancellationToken = default)
    {
        var actorUserId = entry.ActorUserId ?? currentUser.UserId
            ?? throw new InvalidOperationException("Cannot write an audit log entry without an authenticated actor user ID.");

        var rawRoles = entry.ActorRoles is { Count: > 0 }
            ? entry.ActorRoles
            : currentUser.Roles;

        var actorRoles = rawRoles
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (actorRoles.Length == 0)
        {
            throw new InvalidOperationException("Cannot write an audit log entry without at least one actor role.");
        }

        var rawTraceId = entry.TraceId ?? currentUser.TraceId;
        var traceId = string.IsNullOrWhiteSpace(rawTraceId)
            ? null
            : rawTraceId.Length <= 64 ? rawTraceId : rawTraceId[..64];

        var ipAddress = entry.IpAddress
            ?? (IPAddress.TryParse(currentUser.IpAddress, out var parsedIp) ? parsedIp : null);

        var auditLog = new AuditLog
        {
            ActorUserId = actorUserId,
            ActorRoles = actorRoles,
            Action = entry.Action.Trim(),
            EntitySchema = entry.EntitySchema.Trim(),
            EntityName = entry.EntityName.Trim(),
            EntityId = entry.EntityId,
            Reason = entry.Reason,
            BeforeSnapshot = entry.BeforeSnapshot,
            AfterSnapshot = entry.AfterSnapshot,
            TraceId = traceId,
            IpAddress = ipAddress,
            OccurredAt = clock.UtcNow
        };

        dbContext.AuditLogs.Add(auditLog);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Immediately detach so EF Core never tracks, updates, or deletes an audit log row.
        dbContext.Entry(auditLog).State = EntityState.Detached;
    }
}
