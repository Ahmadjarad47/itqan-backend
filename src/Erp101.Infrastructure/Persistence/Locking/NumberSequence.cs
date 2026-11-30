using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence.Locking;

/// <summary>
/// One row per key in <c>procurement.number_counters</c>. The upsert locks the row until the transaction ends, so two saves
/// cannot take the same number, and a rolled back save gives its number back.
/// </summary>
public sealed class NumberSequence(ApplicationDbContext db) : INumberSequence
{
    public async Task<int> NextAsync(string key, CancellationToken cancellationToken)
    {
        var rows = await db.Database
            .SqlQuery<int>(
                $"""
                INSERT INTO procurement.number_counters AS c (key, value) VALUES ({key}, 1)
                ON CONFLICT (key) DO UPDATE SET value = c.value + 1
                RETURNING c.value AS "Value"
                """)
            .ToListAsync(cancellationToken);
        return rows[0];
    }
}
