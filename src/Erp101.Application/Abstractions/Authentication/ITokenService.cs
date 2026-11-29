using Erp101.Domain.Common;
using Erp101.Domain.People;

namespace Erp101.Application.Abstractions.Authentication;

/// <summary>Issues the JWT access token and manages rotating refresh tokens (stored hashed).</summary>
public interface ITokenService
{
    /// <summary>A fresh access token and refresh token. Without <paramref name="familyId"/> it starts a new session.</summary>
    Task<AuthTokens> IssueAsync(Employee employee, CancellationToken cancellationToken, Guid? familyId = null);

    /// <summary>
    /// Marks a live refresh token as used, in one statement, so only one request can ever exchange it. Run it in the same
    /// transaction as the issue of its successor. Fails when the token is unknown, expired, revoked or already used.
    /// </summary>
    Task<Result<RedeemedToken>> RedeemAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>
    /// After a failed redeem: a token that was already rotated means someone else holds a copy. Every session of its employee
    /// ends, access tokens included (their security stamp changes). Returns that employee.
    /// </summary>
    Task<Guid?> EndSessionsIfReusedAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>Sign-out: ends the whole session of this token, whichever rotation of it is presented.</summary>
    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>Ends every session of the employee (deactivation, password change or reset).</summary>
    Task RevokeAllAsync(Guid employeeId, CancellationToken cancellationToken);
}
