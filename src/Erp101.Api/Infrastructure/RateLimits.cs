namespace Erp101.Api.Infrastructure;

public static class RateLimits
{
    /// <summary>Per employee, for reads whose cost grows with the whole history.</summary>
    public const string Heavy = "heavy";
}
