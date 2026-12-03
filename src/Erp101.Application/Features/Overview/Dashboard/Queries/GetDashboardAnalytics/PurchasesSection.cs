namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>
/// Requests not received yet and the late ones; opened and received per bucket; the funnel by first open stage (one entry per stage
/// and a last one for the completed); the most late; and the value of purchase orders placed per bucket, null without
/// <c>costing.view</c>.
/// </summary>
public sealed record PurchasesSection(
    int Open,
    int Late,
    Trend Opened,
    Trend Received,
    IReadOnlyList<int> Stages,
    IReadOnlyList<LatePurchase> MostLate,
    Trend? Spend);
