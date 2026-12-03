namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>
/// The period shown (<see cref="From"/>..<see cref="Today"/>) and the one before it, cut in UTC days. Daily buckets up to 30 days,
/// weekly beyond, so a series never has more than 30 points.
/// </summary>
internal sealed record AnalyticsWindow(DateOnly Today, int Range)
{
    public int BucketDays => Range > 30 ? 7 : 1;

    public int Buckets => (Range + BucketDays - 1) / BucketDays;

    public DateOnly From => Today.AddDays(1 - Range);

    public DateOnly PreviousFrom => From.AddDays(-Range);

    public DateTimeOffset PreviousFromAt => new(PreviousFrom.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    /// <summary>Spreads per-day figures over the buckets; days before the period add to the previous total, others are ignored.</summary>
    public Trend Split(IEnumerable<(DateOnly Day, decimal Value)> days)
    {
        var series = new decimal[Buckets];
        var previous = 0m;
        foreach (var (day, value) in days)
        {
            if (day >= From && day <= Today)
            {
                series[(day.DayNumber - From.DayNumber) / BucketDays] += value;
            }
            else if (day >= PreviousFrom && day < From)
            {
                previous += value;
            }
        }

        return new Trend(series, previous);
    }
}
