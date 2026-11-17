using Erp101.Domain.Common;
using Erp101.Domain.People;

namespace Erp101.Application.Abstractions.Authentication;

/// <summary>Issues the JWT access token and manages rotating refresh tokens (stored hashed).</summary>
public interface ITokenService
{
    /// <summary>Starts a new session: a fresh access token and a fresh refresh token.</summary>
    Task<AuthTokens> IssueAsync(Employee employee, CancellationToken cancellationToken);

    /// <summary>
    /// Rotates a refresh token. Fails when it is unknown, expired or revoked; presenting an already
    /// rotated token revokes every session of its employee.
    /// </summary>
    Task<Result<Guid>> RedeemAsync(string refreshToken, CancellationToken cancellationToken);

    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>Ends every session of the employee (deactivation, password change or reset).</summary>
    Task RevokeAllAsync(Guid employeeId, CancellationToken cancellationToken);
}
