namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>
/// One headline figure. A flow (completed, opened…) has the period before for <c>Previous</c> and its series; a snapshot (open, late…)
/// has neither. <c>DeltaPercent</c> is null when there is nothing to compare with.
/// </summary>
public sealed record Kpi(string Key, decimal Value, decimal? Previous, decimal? DeltaPercent, IReadOnlyList<decimal> Series)
{
    public static Kpi Snapshot(string key, decimal value) => new(key, value, null, null, []);

    public static Kpi Flow(string key, Trend trend) =>
        new(key, trend.Total, trend.Previous, trend.Previous == 0 ? null : Math.Round((trend.Total - trend.Previous) * 100 / trend.Previous, 1), trend.Series);
}
