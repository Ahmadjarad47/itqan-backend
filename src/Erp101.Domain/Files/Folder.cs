using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>
/// A folder of a component's files (spec 18): a tree per component, files inside. Whether the parent exists, the depth, the count and the
/// sibling names are the handler's (they need the whole tree). Rule numbers refer to docs/modules/18-component-folders.md §4.
/// </summary>
public sealed class Folder : AuditableEntity
{
    private Folder() { }

    private Folder(Guid id) : base(id) { }

    public AttachmentOwnerType OwnerType { get; private set; }

    public Guid OwnerId { get; private set; }

    /// <summary>Null is the component's top level.</summary>
    public Guid? ParentId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>D1. <paramref name="id"/> is only given by tests and the migration.</summary>
    public static Result<Folder> Create(AttachmentOwnerType ownerType, Guid ownerId, Guid? parentId, string name, Guid? id = null)
    {
        if (ownerType != AttachmentOwnerType.BomNode)
        {
            return FolderErrors.OwnerNotSupported;
        }

        var cleaned = FolderRules.CleanName(name);
        if (cleaned.IsFailure)
        {
            return cleaned.Error;
        }

        var folder = id is { } fixedId ? new Folder(fixedId) : new Folder();
        folder.OwnerType = ownerType;
        folder.OwnerId = ownerId;
        folder.ParentId = parentId;
        folder.Name = cleaned.Value;
        return folder;
    }

    public Result Rename(string name)
    {
        var cleaned = FolderRules.CleanName(name);
        if (cleaned.IsFailure)
        {
            return cleaned.Error;
        }

        Name = cleaned.Value;
        return Result.Success();
    }

    /// <summary>D3: the cycle and depth checks are made by the caller with <see cref="FolderRules"/>.</summary>
    public void MoveTo(Guid? parentId) => ParentId = parentId;
}
