namespace Erp101.Application.Abstractions.Backups;

/// <summary>
/// <paramref name="Active"/> while a restore runs (<paramref name="Operation"/> = <c>restore</c>). <paramref name="Outcome"/> is the end of the
/// last restore (kept for a day), for the screen that waited for it.
/// </summary>
public sealed record MaintenanceStatus(bool Active, string? Operation, DateTimeOffset? StartedAt, MaintenanceOutcome? Outcome)
{
    public static readonly MaintenanceStatus Idle = new(false, null, null, null);
}
