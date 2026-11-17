using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Erp101.Infrastructure.Authentication;

/// <summary>
/// JWT access tokens (HMAC-SHA256) carrying only identity, never permissions: <c>sub</c>, <c>email</c>,
/// <c>name</c> and <c>sst</c> (security stamp, so a password change or reset kills old tokens).
/// Refresh tokens are 64 random bytes, stored as SHA-256 hashes, rotated on every use.
/// </summary>
internal sealed class TokenService(ApplicationDbContext db, IOptions<JwtOptions> options, TimeProvider time) : ITokenService
{
    public const string SecurityStampClaim = "sst";

    private readonly JwtOptions _options = options.Value;

    public async Task<AuthTokens> IssueAsync(Employee employee, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var accessExpires = now.AddMinutes(_options.AccessTokenMinutes);

        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = accessExpires.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey(_options), SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, employee.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, employee.Email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Name, employee.Name),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim(SecurityStampClaim, employee.SecurityStamp ?? string.Empty),
            ]),
        });

        var (refreshToken, entity) = NewRefreshToken(employee.Id, now);
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return new AuthTokens(accessToken, accessExpires, refreshToken, entity.ExpiresAt);
    }

    public async Task<Result<Guid>> RedeemAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == Hash(refreshToken), cancellationToken);
        if (stored is null)
        {
            return Result.Failure<Guid>(Domain.People.AuthErrors.InvalidRefreshToken);
        }

        // Reuse of a rotated token: someone else has it. End every session of this employee.
        if (stored.RotatedAt is not null)
        {
            await RevokeAllAsync(stored.EmployeeId, cancellationToken);
            return Result.Failure<Guid>(Domain.People.AuthErrors.InvalidRefreshToken);
        }

        if (!stored.IsActive(now))
        {
            return Result.Failure<Guid>(Domain.People.AuthErrors.InvalidRefreshToken);
        }

        // The caller issues the replacement (IssueAsync) right after.
        stored.Rotate(now);
        await db.SaveChangesAsync(cancellationToken);
        return stored.EmployeeId;
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == Hash(refreshToken), cancellationToken);
        if (stored is not null)
        {
            stored.Revoke(time.GetUtcNow());
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RevokeAllAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.EmployeeId == employeeId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    internal static SymmetricSecurityKey SigningKey(JwtOptions options) => new(Encoding.UTF8.GetBytes(options.SigningKey));

    private (string Token, RefreshToken Entity) NewRefreshToken(Guid employeeId, DateTimeOffset now)
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        return (token, new RefreshToken
        {
            EmployeeId = employeeId,
            TokenHash = Hash(token),
            CreatedAt = now,
            ExpiresAt = now.AddDays(_options.RefreshTokenDays),
        });
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
