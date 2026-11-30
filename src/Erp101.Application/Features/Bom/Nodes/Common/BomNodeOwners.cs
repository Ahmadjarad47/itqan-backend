using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>The names of the people responsible for components, so a screen shows them without listing every employee.</summary>
internal static class BomNodeOwners
{
    public static async Task<string?> NameAsync(IApplicationDbContext db, BomNode node, CancellationToken cancellationToken) =>
        node.OwnerId is { } id
            ? await db.Employees.AsNoTracking().Where(e => e.Id == id).Select(e => e.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

    /// <summary>The names of every owner among the components, in one read.</summary>
    public static async Task<Dictionary<Guid, string>> NamesAsync(
        IApplicationDbContext db, IEnumerable<BomNode> nodes, CancellationToken cancellationToken)
    {
        var ids = nodes.Select(n => n.OwnerId).OfType<Guid>().Distinct().ToList();
        return await db.Employees.AsNoTracking().Where(e => ids.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => e.Name, cancellationToken);
    }
}
