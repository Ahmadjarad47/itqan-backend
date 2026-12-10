using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetOfficeContent;

/// <summary>O1: the bytes of a file for the document server, authorised only by the link token (<paramref name="Token"/>).</summary>
public sealed record GetOfficeContentQuery(Guid Id, string? Token) : IQuery<FileDownload>;
