using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Erp101.Infrastructure.Backups;

/// <summary>B13: one-time download tokens in Redis. Spending one is a single <c>GETDEL</c>, so two requests cannot both get it.</summary>
public sealed class DownloadLinks(IConnectionMultiplexer redis, IOptions<BackupOptions> options)
{
    private const string Prefix = "erp101:backup:link:";

    public sealed record Link(Guid BackupId, Guid ActorId, string ActorName);

    public TimeSpan Lifetime => TimeSpan.FromSeconds(Math.Max(1, options.Value.DownloadLinkSeconds));

    public async Task<string> IssueAsync(Link link)
    {
        var token = Base64Url(RandomNumberGenerator.GetBytes(32));
        await redis.GetDatabase().StringSetAsync(Prefix + token, JsonSerializer.Serialize(link), Lifetime);
        return token;
    }

    /// <summary>Null when the token is unknown, expired or already spent.</summary>
    public async Task<Link?> SpendAsync(string token)
    {
        if (token.Length is 0 or > 100 || token.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_')))
        {
            return null;
        }

        var value = await redis.GetDatabase().StringGetDeleteAsync(Prefix + token);
        return value.IsNullOrEmpty ? null : JsonSerializer.Deserialize<Link>((string)value!);
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
