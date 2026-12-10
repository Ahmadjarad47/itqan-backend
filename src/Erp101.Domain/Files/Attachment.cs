using System.Text.Json;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Domain.Files;

/// <summary>
/// The metadata of a file kept in object storage (spec 09). Attachments are outside their owner's aggregate: attaching or removing one
/// never changes the owner's version. Rule numbers refer to docs/modules/09-files-live.md §4.
/// </summary>
public sealed class Attachment : AuditableEntity
{
    public const int ContentTypeMaxLength = 150;

    private Attachment() { }

    private Attachment(Guid id) : base(id) { }

    public AttachmentOwnerType OwnerType { get; private set; }

    public Guid OwnerId { get; private set; }

    /// <summary>The purchase stage of a <see cref="AttachmentOwnerType.Purchase"/> attachment; null for every other owner.</summary>
    public PurchaseStageKey? SubKey { get; private set; }

    /// <summary>The contact, quote or award inside the purchase request the file belongs to (spec 11, T24); null for the stage itself.</summary>
    public Guid? SubId { get; private set; }

    public AttachmentKind Kind { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long Size { get; private set; }

    /// <summary>Where the bytes are: <c>&lt;owner type&gt;/&lt;owner id&gt;/&lt;id&gt;</c>. Never contains the user's file name.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    public Guid? UploadedBy { get; private set; }

    /// <summary>The folder of a component file (spec 18, D2); null is the component's top level and every other owner's only place.</summary>
    public Guid? FolderId { get; private set; }

    /// <summary>V1: a DWG starts <see cref="Files.PreviewStatus.Pending"/>; every other file is <see cref="Files.PreviewStatus.None"/>.</summary>
    public PreviewStatus PreviewStatus { get; private set; }

    /// <summary>The object key of the viewable copy (the DXF of a DWG) once <see cref="PreviewStatus"/> is ready.</summary>
    public string? PreviewKey { get; private set; }

    /// <summary>D2, D3: the caller has checked that the folder exists and is the same component's. Only component files have folders.</summary>
    public Result MoveTo(Guid? folderId)
    {
        if (folderId is not null && (OwnerType != AttachmentOwnerType.BomNode || Kind == AttachmentKind.Image))
        {
            return FolderErrors.OwnerNotSupported;
        }

        FolderId = folderId;
        return Result.Success();
    }

    /// <summary>V1: the DXF copy is stored at <paramref name="key"/> and the file can be viewed.</summary>
    public void MarkPreviewReady(string key)
    {
        PreviewKey = key;
        PreviewStatus = PreviewStatus.Ready;
    }

    /// <summary>V1: the conversion failed; the original stays downloadable.</summary>
    public void MarkPreviewFailed()
    {
        PreviewKey = null;
        PreviewStatus = PreviewStatus.Failed;
    }

    /// <summary>
    /// O2, O3: the edited bytes replaced the stored object. The name, kind and folder stay; the size changes and <c>UpdatedAt</c> is touched,
    /// so the row is always saved and its version moves even when the size is the same.
    /// </summary>
    public Result ReplaceContent(long size, long maxBytes, DateTimeOffset at, Guid? by)
    {
        if (size <= 0)
        {
            return FileErrors.Empty;
        }

        var limit = AttachmentRules.MaxBytesFor(Kind, maxBytes); // O3
        if (size > limit)
        {
            return FileErrors.TooLarge(limit);
        }

        Size = size;
        SetUpdated(at, by);
        return Result.Success();
    }

    /// <summary>
    /// Spec 19, T4: the same file under another owner (and folder): a new row and a new storage key; the bytes are copied by the caller.
    /// A ready preview is copied too (its key follows the new storage key), a pending one is queued again, a failed one stays failed.
    /// </summary>
    public Attachment CopyTo(Guid ownerId, Guid? folderId)
    {
        var copy = new Attachment
        {
            OwnerType = OwnerType,
            OwnerId = ownerId,
            SubKey = SubKey,
            SubId = SubId,
            Kind = Kind,
            FileName = FileName,
            ContentType = ContentType,
            Size = Size,
            UploadedBy = UploadedBy,
            FolderId = folderId,
            PreviewStatus = PreviewStatus,
        };
        copy.StorageKey = $"{JsonNamingPolicy.KebabCaseLower.ConvertName(OwnerType.ToString())}/{ownerId}/{copy.Id}";
        copy.PreviewKey = PreviewKey is null ? null : copy.StorageKey + ".dxf";
        return copy;
    }

    /// <summary>A picture is served as what its bytes are, even when the upload claimed another picture type.</summary>
    public void UseDetectedImageType(string detected) => ContentType = detected;

    /// <summary>A1 to A3 and I1, I2 (the shape; that the owner exists and the count is the handler's). <paramref name="id"/> is only given by tests.</summary>
    public static Result<Attachment> Create(
        AttachmentOwnerType ownerType,
        Guid ownerId,
        PurchaseStageKey? subKey,
        AttachmentKind kind,
        string fileName,
        string contentType,
        long size,
        long maxBytes,
        Guid? uploadedBy,
        Guid? id = null,
        Guid? subId = null,
        IReadOnlyCollection<string>? allowedExtensions = null,
        Guid? folderId = null)
    {
        var name = AttachmentRules.CleanName(fileName);
        if (name.IsFailure)
        {
            return name.Error;
        }

        if ((ownerType == AttachmentOwnerType.Purchase) != (subKey is not null))
        {
            return FileErrors.InvalidStage;
        }

        if (subId is not null && subKey is null)
        {
            return FileErrors.InvalidStage;
        }

        if (kind != AttachmentKind.Document && ownerType != AttachmentOwnerType.BomNode)
        {
            return FileErrors.KindNotAllowed;
        }

        if (folderId is not null && (ownerType != AttachmentOwnerType.BomNode || kind == AttachmentKind.Image)) // D2
        {
            return FolderErrors.OwnerNotSupported;
        }

        if (!AttachmentRules.IsAllowed(kind, name.Value, allowedExtensions)) // A1, spec 17 F3
        {
            return FileErrors.ExtensionNotAllowed(kind, kind == AttachmentKind.Image || allowedExtensions is null ? AttachmentRules.AllowedExtensions(kind) : allowedExtensions);
        }

        if (kind == AttachmentKind.Image && !AttachmentRules.IsImageContentType(contentType)) // I1
        {
            return FileErrors.ContentTypeNotAllowed;
        }

        if (size <= 0)
        {
            return FileErrors.Empty;
        }

        var limit = AttachmentRules.MaxBytesFor(kind, maxBytes); // I2
        if (size > limit)
        {
            return FileErrors.TooLarge(limit);
        }

        var attachment = id is { } fixedId ? new Attachment(fixedId) : new Attachment();
        attachment.OwnerType = ownerType;
        attachment.OwnerId = ownerId;
        attachment.SubKey = subKey;
        attachment.SubId = subId;
        attachment.Kind = kind;
        attachment.FileName = name.Value;
        // Never the client's text: a picture gets its allowed type, everything else the type of its extension.
        attachment.ContentType = kind == AttachmentKind.Image
            ? AttachmentRules.CanonicalImageType(contentType)!
            : AttachmentRules.ContentTypeFor(name.Value);
        attachment.Size = size;
        attachment.UploadedBy = uploadedBy;
        attachment.FolderId = folderId;
        attachment.PreviewStatus = AttachmentRules.ExtensionOf(name.Value) == "dwg" ? PreviewStatus.Pending : PreviewStatus.None; // V1
        attachment.StorageKey = $"{JsonNamingPolicy.KebabCaseLower.ConvertName(ownerType.ToString())}/{ownerId}/{attachment.Id}";
        return attachment;
    }
}
