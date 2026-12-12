namespace Erp101.Application.Abstractions.Backups;

/// <summary>B13: <paramref name="Url"/> is relative to the server (<c>/api/v1/system/backups/download?token=…</c>).</summary>
public sealed record BackupDownloadLink(string Url, DateTimeOffset ExpiresAt);
