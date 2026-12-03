namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>Every project, the ones in progress, and a count per status in the order of <c>ProjectStatus</c>.</summary>
public sealed record ProjectsSection(int Total, int Active, IReadOnlyList<int> ByStatus);
