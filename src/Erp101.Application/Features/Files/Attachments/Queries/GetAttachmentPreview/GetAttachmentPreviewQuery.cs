using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetAttachmentPreview;

/// <summary>V1: the DXF copy of a DWG file. The caller disposes <see cref="FileDownload.Content"/>.</summary>
public sealed record GetAttachmentPreviewQuery(Guid Id) : IQuery<FileDownload>;
