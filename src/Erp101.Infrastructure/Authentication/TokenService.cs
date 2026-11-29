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

    public async Task<AuthTokens> IssueAsync(Employee employee, CancellationToken cancellationToken, Guid? familyId = null)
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

        var (refreshToken, entity) = NewRefreshToken(employee, familyId ?? Guid.CreateVersion7(), now);
        db.RefreshTokens.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return new AuthTokens(accessToken, accessExpires, refreshToken, entity.ExpiresAt);
    }

    public async Task<Result<RedeemedToken>> RedeemAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var hash = Hash(refreshToken);

        // The condition and the write are one statement: of two requests presenting this token, one changes no row.
        var rotated = await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RotatedAt == null && t.RevokedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RotatedAt, now).SetProperty(t => t.RevokedAt, now), cancellationToken);
        if (rotated != 1)
        {
            return Result.Failure<RedeemedToken>(Domain.People.AuthErrors.InvalidRefreshToken);
        }

        return await db.RefreshTokens.AsNoTracking()
            .Where(t => t.TokenHash == hash)
            .Select(t => new RedeemedToken(t.EmployeeId, t.FamilyId, t.SecurityStamp))
            .SingleAsync(cancellationToken);
    }

    public async Task<Guid?> EndSessionsIfReusedAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        var employeeId = await db.RefreshTokens.AsNoTracking()
            .Where(t => t.TokenHash == hash && t.RotatedAt != null)
            .Select(t => (Guid?)t.EmployeeId)
            .SingleOrDefaultAsync(cancellationToken);
        if (employeeId is not { } id)
        {
            return null;
        }

        var stamp = Guid.NewGuid().ToString("N");
        await db.Users.Where(e => e.Id == id).ExecuteUpdateAsync(s => s.SetProperty(e => e.SecurityStamp, stamp), cancellationToken);
        await RevokeAllAsync(id, cancellationToken);
        return id;
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        var now = time.GetUtcNow();
        var family = db.RefreshTokens.Where(t => t.TokenHash == hash).Select(t => t.FamilyId);
        await db.RefreshTokens
            .Where(t => family.Contains(t.FamilyId) && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    public async Task RevokeAllAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.EmployeeId == employeeId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    internal static SymmetricSecurityKey SigningKey(JwtOptions options) => new(Encoding.UTF8.GetBytes(options.SigningKey));

    private (string Token, RefreshToken Entity) NewRefreshToken(Employee employee, Guid familyId, DateTimeOffset now)
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        return (token, new RefreshToken
        {
            EmployeeId = employee.Id,
            FamilyId = familyId,
            SecurityStamp = employee.SecurityStamp ?? string.Empty,
            TokenHash = Hash(token),
            CreatedAt = now,
            ExpiresAt = now.AddDays(_options.RefreshTokenDays),
        });
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
