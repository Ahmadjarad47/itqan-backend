namespace Erp101.Application.Abstractions.Authentication;

/// <summary>
/// Limits password guessing. An attempt is counted before the password is checked, in one atomic step, so guesses sent at the
/// same time cannot all slip under the limit. Nothing about it depends on whether the account exists.
/// </summary>
public interface ILoginThrottle
{
    /// <summary>
    /// Counts an attempt on <paramref name="account"/> from <paramref name="client"/>. False when that client, or the account
    /// across all clients, has used up its attempts: the password must then not be accepted.
    /// </summary>
    Task<bool> TryBeginAttemptAsync(string account, string client, CancellationToken cancellationToken);

    /// <summary>The attempt had the right password: this client starts over, and the account total is given the attempt back.</summary>
    Task SucceededAsync(string account, string client, CancellationToken cancellationToken);

    /// <summary>Forgets every attempt on the account (an administrator reset its password).</summary>
    Task ClearAsync(string account, CancellationToken cancellationToken);
}
