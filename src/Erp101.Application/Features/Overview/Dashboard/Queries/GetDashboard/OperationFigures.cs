namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

/// <summary>
/// Unfinished operations that have started, the ones past their latest finish, and the first of those starting within a week,
/// by latest finish.
/// </summary>
public sealed record OperationFigures(int Running, int Late, IReadOnlyList<UpcomingOperation> Upcoming);
