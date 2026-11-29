using System.ComponentModel.DataAnnotations;

namespace Erp101.Infrastructure.Authentication;

/// <summary>
/// <c>Auth:Lockout</c>. The limit per client stops guessing from one address without letting that address lock the owner out
/// from theirs; the higher limit on the whole account stops guessing spread over many addresses.
/// </summary>
public sealed class LockoutOptions
{
    public const string Section = "Auth:Lockout";

    [Range(1, 1000)]
    public int PerAccountAndClient { get; init; } = 5;

    [Range(1, 100_000)]
    public int PerAccount { get; init; } = 30;

    [Range(1, 1440)]
    public int Minutes { get; init; } = 15;
}
