using System.Security.Cryptography;
using System.Text;
using Erp101.Application.Abstractions.Authentication;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Erp101.Infrastructure.Authentication;

/// <summary>
/// One Redis hash per account: the field <c>*</c> counts all attempts, one field per client counts its own. The window starts
/// at the first attempt. Lua makes "check the limits and count" a single step.
/// </summary>
internal sealed class RedisLoginThrottle(IConnectionMultiplexer redis, IOptions<LockoutOptions> options) : ILoginThrottle
{
    private const string Total = "*";

    private const string TryBegin = """
        local mine = tonumber(redis.call('HGET', KEYS[1], ARGV[1]) or '0')
        local all = tonumber(redis.call('HGET', KEYS[1], '*') or '0')
        if mine >= tonumber(ARGV[2]) or all >= tonumber(ARGV[3]) then
            return 0
        end
        redis.call('HINCRBY', KEYS[1], ARGV[1], 1)
        redis.call('HINCRBY', KEYS[1], '*', 1)
        if redis.call('PTTL', KEYS[1]) < 0 then
            redis.call('PEXPIRE', KEYS[1], ARGV[4])
        end
        return 1
        """;

    private const string Succeeded = """
        if redis.call('EXISTS', KEYS[1]) == 1 then
            redis.call('HDEL', KEYS[1], ARGV[1])
            redis.call('HINCRBY', KEYS[1], '*', -1)
        end
        return 1
        """;

    private readonly LockoutOptions _options = options.Value;

    public async Task<bool> TryBeginAttemptAsync(string account, string client, CancellationToken cancellationToken)
    {
        var window = (long)TimeSpan.FromMinutes(_options.Minutes).TotalMilliseconds;
        var allowed = await redis.GetDatabase().ScriptEvaluateAsync(
            TryBegin, [Key(account)], [client, _options.PerAccountAndClient, _options.PerAccount, window]);
        return (int)allowed == 1;
    }

    public Task SucceededAsync(string account, string client, CancellationToken cancellationToken)
    {
        if (client == Total)
        {
            throw new ArgumentException("Reserved client key.", nameof(client));
        }

        return redis.GetDatabase().ScriptEvaluateAsync(Succeeded, [Key(account)], [client]);
    }

    public Task ClearAsync(string account, CancellationToken cancellationToken) => redis.GetDatabase().KeyDeleteAsync(Key(account));

    // Hashed: Redis keys must not hold e-mail addresses.
    private static RedisKey Key(string account) => "erp101:auth:attempts:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(account)));
}
