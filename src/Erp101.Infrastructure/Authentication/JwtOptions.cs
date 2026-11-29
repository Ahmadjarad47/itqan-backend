using System.ComponentModel.DataAnnotations;

namespace Erp101.Infrastructure.Authentication;

/// <summary>Section <c>Jwt</c>. In production the signing key comes from <c>Jwt__SigningKey</c>.</summary>
public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; init; } = "erp101";

    [Required]
    public string Audience { get; init; } = "erp101";

    /// <summary>HMAC-SHA256 key, at least 32 characters.</summary>
    /// <summary>Keys printed in this repository: the development settings and earlier versions of .env.example.</summary>
    public static bool IsPublished(string key) =>
        key.StartsWith("dev-only-", StringComparison.Ordinal) || key.StartsWith("change-me", StringComparison.Ordinal);

    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 120)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 7;
}
