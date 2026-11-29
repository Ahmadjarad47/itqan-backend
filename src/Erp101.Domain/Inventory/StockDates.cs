namespace Erp101.Domain.Inventory;

/// <summary>What "today" means for a stock movement.</summary>
public static class StockDates
{
    /// <summary>
    /// The latest calendar date anywhere on earth (UTC+14). Clients send their local date, so a strict UTC "today" would refuse
    /// today's receipt east of Greenwich every night after midnight.
    /// </summary>
    public static DateOnly LatestToday(DateTimeOffset now) => DateOnly.FromDateTime(now.UtcDateTime.AddHours(14));
}
