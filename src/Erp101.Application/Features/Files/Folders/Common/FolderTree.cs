using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Folders.Common;

/// <summary>A component's whole folder tree in memory (at most <see cref="FolderRules.MaxPerOwner"/> folders), for the depth, cycle and name checks.</summary>
internal sealed class FolderTree(IReadOnlyList<Folder> folders)
{
    public IReadOnlyList<Folder> Folders { get; } = folders;

    public IReadOnlyDictionary<Guid, Guid?> Parents { get; } = folders.ToDictionary(f => f.Id, f => f.ParentId);

    public static async Task<FolderTree> LoadAsync(IApplicationDbContext db, AttachmentOwnerType ownerType, Guid ownerId, CancellationToken cancellationToken) =>
        new(await db.Folders.Where(f => f.OwnerType == ownerType && f.OwnerId == ownerId).ToListAsync(cancellationToken));

    /// <summary>D1: another folder under <paramref name="parentId"/> already has this name (ignoring case).</summary>
    public bool NameTaken(Guid? parentId, string name, Guid? except = null) =>
        Folders.Any(f => f.ParentId == parentId && f.Id != except && FolderRules.SameName(f.Name, name));
}
