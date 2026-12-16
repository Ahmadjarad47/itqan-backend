using System.Globalization;
using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Lines.Common;

internal static class LineChecks
{
    /// <summary>A blank code means "generate one": LINE-001, LINE-002 … skipping any code already taken (e.g. a hand-typed LINE-003).</summary>
    public static async Task<string> NewCodeAsync(IApplicationDbContext db, INumberSequence sequence, CancellationToken cancellationToken)
    {
        while (true)
        {
            var number = await sequence.NextAsync("LINE", cancellationToken);
            var code = string.Create(CultureInfo.InvariantCulture, $"LINE-{number:000}");
            if (!await db.Lines.AnyAsync(l => l.Code == code, cancellationToken))
            {
                return code;
            }
        }
    }

    /// <summary>Line names are unique overall, ignoring case and surrounding spaces. <paramref name="exceptId"/> is the line being edited.</summary>
    public static async Task<bool> NameTakenAsync(IApplicationDbContext db, string name, Guid? exceptId, CancellationToken cancellationToken)
    {
        // Compared in memory: the list of lines is short, and the comparison must ignore case the same way for Arabic and Latin names.
        var names = await db.Lines.AsNoTracking().Where(l => l.Id != exceptId).Select(l => l.Name).ToListAsync(cancellationToken);
        return names.Exists(n => string.Equals(n.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
