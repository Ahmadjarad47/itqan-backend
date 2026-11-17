namespace Erp101.Application.Abstractions.Authentication;

/// <summary>
/// What an employee may do right now: active flag, security stamp and effective permissions.
/// Cached in Redis (<c>perm:{employeeId}</c>, 10 minutes) and cleared on every change that affects it,
/// so a removed permission is refused on the very next request (not after the JWT expires).
/// </summary>
public interface IAccessService
{
    /// <summary>Null when the employee does not exist.</summary>
    Task<UserAccess?> GetAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task InvalidateAsync(Guid employeeId, CancellationToken cancellationToken = default);

    /// <summary>Clears every employee holding the role (its permissions changed).</summary>
    Task InvalidateRoleAsync(Guid roleId, CancellationToken cancellationToken = default);
}
