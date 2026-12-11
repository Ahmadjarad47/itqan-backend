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

    /// <summary>
    /// Runs a read in one snapshot of the database (a REPEATABLE READ transaction: no locks, nothing written). Every query inside sees
    /// the same data. Needed by paged lists that load child collections: with split queries the children are read by a second query
    /// that pages again, and a row added between the two moved the page, so one parent came back without its children (a 500 under load).
    /// Also keeps a list's total and its page in agreement.
    /// </summary>
    Task<T> InSnapshotAsync<T>(Func<CancellationToken, Task<T>> read, CancellationToken cancellationToken = default);
}
