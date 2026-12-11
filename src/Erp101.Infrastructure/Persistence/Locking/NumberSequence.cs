using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence.Locking;

/// <summary>
/// One row per key in <c>procurement.number_counters</c>. The upsert locks the row until the transaction ends, so two saves
/// cannot take the same number, and a rolled back save gives its number back.
/// </summary>
public sealed class NumberSequence(ApplicationDbContext db) : INumberSequence
{
    public Task<int> NextAsync(string key, CancellationToken cancellationToken) => NextAsync(key, 0, cancellationToken);

    /// <summary>
    /// GREATEST lets a counter that starts on existing data (PR, TSK, MR numbers were counted from the table before) continue after
    /// the highest number, and catch up if a number was ever written another way.
    /// </summary>
    public async Task<int> NextAsync(string key, int floor, CancellationToken cancellationToken)
    {
        var first = Math.Max(floor, 0) + 1;
        var rows = await db.Database
            .SqlQuery<int>(
                $"""
                INSERT INTO procurement.number_counters AS c (key, value) VALUES ({key}, {first})
                ON CONFLICT (key) DO UPDATE SET value = GREATEST(c.value, {first} - 1) + 1
                RETURNING c.value AS "Value"
                """)
            .ToListAsync(cancellationToken);
        return rows[0];
    }
}
