using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence.Locking;

/// <summary>PostgreSQL implementation of <see cref="IDbLocks"/>: advisory transaction locks and <c>FOR SHARE</c>/<c>FOR UPDATE</c>.</summary>
public sealed class DbLocks(ApplicationDbContext db) : IDbLocks
{
    /// <summary>The 64-bit advisory lock key of a named resource.</summary>
    public static long Key(string resource, Guid? id) =>
        BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes($"{resource}:{id}")));

    public async Task LockAsync(string resource, Guid? id, CancellationToken cancellationToken)
    {
        RequireTransaction();
        var key = Key(resource, id);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
    }

    public async Task<bool> LockRowAsync<TEntity>(Guid id, RowLock mode, CancellationToken cancellationToken)
        where TEntity : Entity
    {
        RequireTransaction();

        var type = db.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not mapped.");
        var table = type.GetTableName()!;
        var from = type.GetSchema() is { } schema ? $"\"{schema}\".\"{table}\"" : $"\"{table}\"";
        var clause = mode == RowLock.Update ? "FOR UPDATE" : "FOR SHARE";

        // The table name and the clause come from the EF model and this method; only the id is a value, sent as a parameter.
        var sql = "SELECT 1 AS \"Value\" FROM " + from + " WHERE id = {0} AND is_deleted = false " + clause;
        var rows = await db.Database.SqlQueryRaw<int>(sql, id).ToListAsync(cancellationToken);
        return rows.Count > 0;
    }

    private void RequireTransaction()
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("A database lock needs a transaction: call it inside IUnitOfWork.InTransactionAsync.");
        }
    }
}
