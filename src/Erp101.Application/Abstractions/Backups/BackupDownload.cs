namespace Erp101.Application.Abstractions.Backups;

/// <summary>The archive to stream; the caller disposes <paramref name="Content"/>.</summary>
public sealed record BackupDownload(Stream Content, string FileName, long Length);
