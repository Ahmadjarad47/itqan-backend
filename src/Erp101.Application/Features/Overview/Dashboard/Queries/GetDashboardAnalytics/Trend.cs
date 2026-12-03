namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>A figure per bucket of the period, its total, and the total of the same length of time right before it.</summary>
public sealed record Trend(IReadOnlyList<decimal> Series, decimal Previous)
{
    public decimal Total => Series.Sum();
}
