namespace Erp101.Infrastructure.Backups;

/// <summary>Settings of the backups (section <c>Backups</c>, spec 20 §2 and §7).</summary>
public sealed class BackupOptions
{
    public const string Section = "Backups";

    /// <summary>Where the archives and their manifests are kept. A relative path is taken from the content root. All-in-one image: <c>/data/backups</c>.</summary>
    public string Directory { get; set; } = "backups";

    /// <summary>The folder with <c>pg_dump</c> and <c>pg_restore</c>; empty means the PATH.</summary>
    public string ToolsDirectory { get; set; } = string.Empty;

    /// <summary>B13: how long a download link lives.</summary>
    public int DownloadLinkSeconds { get; set; } = 60;

    /// <summary>B9: how long a restore waits for requests already running before it ends the database sessions.</summary>
    public int DrainSeconds { get; set; } = 10;
}
