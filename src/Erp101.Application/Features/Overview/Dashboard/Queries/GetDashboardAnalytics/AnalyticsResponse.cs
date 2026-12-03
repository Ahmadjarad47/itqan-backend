namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>
/// The analytics dashboard. Series cover <c>From</c>..<c>To</c> in buckets of <c>BucketDays</c>, oldest first. A section is null
/// when the caller may not see it, so a zero always means zero.
/// </summary>
public sealed record AnalyticsResponse(
    int Range,
    int BucketDays,
    DateOnly From,
    DateOnly To,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<Kpi> Kpis,
    ProjectsSection? Projects,
    ComponentsSection? Components,
    PurchasesSection? Purchases,
    OperationsSection? Operations,
    TasksSection? Tasks,
    StockSection? Stock);
