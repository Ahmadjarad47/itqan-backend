using Erp101.Domain.Common;

namespace Erp101.Application.Abstractions.Data;

/// <summary>
/// Commits all changes of the current command in one database transaction.
/// Command handlers call it once, after the domain operation succeeded.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the work in an explicit transaction, committed only when its result succeeds. Needed when a check and the write
    /// that depends on it must not be separated by another request (see <see cref="IDbLocks"/>). A transient failure re-runs
    /// the whole delegate with an empty change tracker, so everything it reads must be loaded inside it.
    /// </summary>
    Task<TResult> InTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken cancellationToken = default)
        where TResult : Result;
}
