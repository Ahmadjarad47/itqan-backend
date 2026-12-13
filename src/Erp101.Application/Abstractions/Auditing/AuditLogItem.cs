using System.Text.Json;

namespace Erp101.Application.Abstractions.Auditing;

/// <summary>
/// One row of the audit log. <paramref name="Before"/> and <paramref name="After"/> are JSON objects of column values
/// (an update holds only the changed columns); <paramref name="User"/> is null for a change made by the system.
/// <paramref name="RecordName"/> is the record's name, code or title as it was then (taken from an earlier row when this one
/// does not hold it), or empty.
/// </summary>
public sealed record AuditLogItem(
    Guid Id,
    DateTimeOffset At,
    string Entity,
    Guid EntityId,
    AuditLogAction Action,
    AuditLogUser? User,
    string RecordName,
    JsonElement? Before,
    JsonElement? After);
