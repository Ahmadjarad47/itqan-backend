using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;

/// <summary>A5: the file's bytes. The caller disposes <see cref="FileDownload.Content"/>.</summary>
public sealed record DownloadAttachmentQuery(Guid Id) : IQuery<FileDownload>;
