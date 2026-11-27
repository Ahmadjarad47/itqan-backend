namespace Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;

public sealed record FileDownload(Stream Content, string FileName, string ContentType, long Size);
