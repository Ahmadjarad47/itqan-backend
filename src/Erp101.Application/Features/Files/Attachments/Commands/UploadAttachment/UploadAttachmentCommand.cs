using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Files;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Files.Attachments.Commands.UploadAttachment;

/// <summary>
/// A1 to A3, A7: attaches a file to a component, product card, purchase stage (<paramref name="SubKey"/>), stock movement or task. The bytes go to
/// object storage first, then the metadata is saved. The owner's version does not change.
/// </summary>
public sealed record UploadAttachmentCommand(
    AttachmentOwnerType OwnerType,
    Guid OwnerId,
    PurchaseStageKey? SubKey,
    AttachmentKind Kind,
    string FileName,
    string ContentType,
    long Size,
    Stream Content,
    Guid? SubId = null) : ICommand<AttachmentResponse>;
