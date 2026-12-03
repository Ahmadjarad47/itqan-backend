namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>Current (not archived) tasks per status in the order of <c>WorkTaskStatus</c>; created and completed per bucket; the most overdue.</summary>
public sealed record TasksSection(
    IReadOnlyList<int> ByStatus,
    int Overdue,
    Trend Created,
    Trend Completed,
    IReadOnlyList<OverdueTask> MostOverdue);
