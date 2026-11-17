using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Common;

internal static class BomNodeChecks
{
    /// <summary>B4: codes are unique across all projects. <paramref name="exceptId"/> is the node being edited.</summary>
    public static async Task<Result> CodeFreeAsync(IApplicationDbContext db, string code, Guid? exceptId, CancellationToken cancellationToken) =>
        await db.BomNodes.AnyAsync(n => n.Code == code && n.Id != exceptId, cancellationToken)
            ? BomNodeErrors.CodeTaken
            : Result.Success();

    /// <summary>B7: no owner is fine; a given owner must be an employee.</summary>
    public static async Task<Result> OwnerExistsAsync(IApplicationDbContext db, Guid? ownerId, CancellationToken cancellationToken) =>
        ownerId is not { } id || await db.Employees.AnyAsync(e => e.Id == id, cancellationToken)
            ? Result.Success()
            : BomNodeErrors.OwnerNotFound;

    /// <summary>B5: the suggested code for a new child of <paramref name="parent"/>, checked against every project.</summary>
    public static async Task<string> SuggestChildCodeAsync(IApplicationDbContext db, BomNode parent, CancellationToken cancellationToken)
    {
        var prefix = BomTree.ChildCodePrefix(parent);
        var taken = await db.BomNodes.Where(n => n.Code.StartsWith(prefix)).Select(n => n.Code).ToListAsync(cancellationToken);
        return BomTree.SuggestChildCode(parent, taken.ToHashSet(StringComparer.Ordinal));
    }
}
