using Erp101.Domain.Common;

namespace Erp101.Application.Abstractions.Data;

/// <summary>
/// Database locks held until the end of the current <see cref="IUnitOfWork.InTransactionAsync{TResult}"/>. Soft delete means the
/// foreign keys never stop a delete, so a check such as "nothing uses this" must be protected by a lock.
/// To avoid deadlocks, take named locks first, then rows in this order: department, role, supplier, warehouse, material;
/// rows of one type in ascending id order.
/// </summary>
public interface IDbLocks
{
    /// <summary>A named lock for a rule over a whole set of rows (for example "there is always an administrator").</summary>
    Task LockAsync(string resource, Guid? id, CancellationToken cancellationToken);

    /// <summary>Locks one live row. Returns false when it does not exist or is soft-deleted.</summary>
    Task<bool> LockRowAsync<TEntity>(Guid id, RowLock mode, CancellationToken cancellationToken)
        where TEntity : Entity;
}
