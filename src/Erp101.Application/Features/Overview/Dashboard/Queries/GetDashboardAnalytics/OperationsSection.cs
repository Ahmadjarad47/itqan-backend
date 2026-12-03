namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>
/// Unfinished operations that have started and the ones past their latest finish; unfinished per location in the order of
/// <c>OperationLocation</c>; completed per bucket; the first starting within a week; and the most late.
/// </summary>
public sealed record OperationsSection(
    int Running,
    int Late,
    IReadOnlyList<int> ByLocation,
    Trend Completed,
    IReadOnlyList<OperationRow> Upcoming,
    IReadOnlyList<OperationRow> MostLate);
