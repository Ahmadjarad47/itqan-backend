using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>The analytics dashboard over the last <c>RangeDays</c> days (7, 30 or 90), compared with the period before them.</summary>
public sealed record GetDashboardAnalyticsQuery(int RangeDays) : IQuery<AnalyticsResponse>
{
    public const int DefaultRange = 30;

    public static readonly IReadOnlyList<int> Ranges = [7, 30, 90];
}
