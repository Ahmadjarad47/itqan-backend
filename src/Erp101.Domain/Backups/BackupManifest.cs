using Erp101.Domain.Common;

namespace Erp101.Domain.Backups;

/// <summary>
/// The description of one backup (spec 20 §2): the <c>.json</c> beside the archive, and the <c>manifest.json</c> inside it. Backups are files,
/// not rows, so this is also the answer of the API.
/// </summary>
public sealed record BackupManifest
{
    public required Guid Id { get; init; }

    /// <summary><c>erp101-yyyyMMdd-HHmmss</c>: the file name without the extension, and what the administrator types to confirm a restore (B6).</summary>
    public required string Name { get; init; }

    public required BackupKind Kind { get; init; }

    public required BackupStatus Status { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? FinishedAt { get; init; }

    public required BackupActor CreatedBy { get; init; }

    public long DatabaseBytes { get; init; }

    public int FileCount { get; init; }

    public long FileBytes { get; init; }

    public long TotalBytes { get; init; }

    /// <summary>The last EF Core migration applied to the database when it was dumped; null for a database not created by migrations.</summary>
    public string? LastMigration { get; init; }

    public string AppVersion { get; init; } = string.Empty;

    public string? Error { get; init; }

    public bool IsReady => Status == BackupStatus.Ready;

    /// <summary>The backup finished well: the sizes are final.</summary>
    public BackupManifest Succeeded(DateTimeOffset at, long databaseBytes, int fileCount, long fileBytes) => this with
    {
        Status = BackupStatus.Ready,
        FinishedAt = at,
        DatabaseBytes = databaseBytes,
        FileCount = fileCount,
        FileBytes = fileBytes,
        TotalBytes = databaseBytes + fileBytes,
        Error = null,
    };

    /// <summary>B3: the backup did not complete; the reason is kept.</summary>
    public BackupManifest Failed(DateTimeOffset at, string reason) => this with { Status = BackupStatus.Failed, FinishedAt = at, Error = reason };

    /// <summary>B7: a backup made by a newer version has a migration this code does not have.</summary>
    public bool IsKnownTo(IReadOnlyCollection<string> knownMigrations) => LastMigration is null || knownMigrations.Contains(LastMigration);
}
