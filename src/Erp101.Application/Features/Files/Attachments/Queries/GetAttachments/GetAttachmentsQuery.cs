using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Files;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetAttachments;

/// <summary>
/// The files of one owner, oldest first. <paramref name="SubKey"/> narrows a purchase request to one stage; <paramref name="Kind"/> to one kind.
/// Spec 18: a component's files are listed one folder at a time (<paramref name="FolderId"/>, none = the top level) unless <paramref name="All"/> is true.
/// </summary>
public sealed record GetAttachmentsQuery(
    AttachmentOwnerType OwnerType, Guid OwnerId, PurchaseStageKey? SubKey, AttachmentKind? Kind, Guid? SubId = null, Guid? FolderId = null, bool All = false)
    : IQuery<IReadOnlyList<AttachmentResponse>>;
