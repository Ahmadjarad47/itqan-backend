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

    /// <summary>B16: hours between scheduled backups (database + every file); 0 turns them off.</summary>
    public int ScheduleHours { get; set; } = 12;

    /// <summary>B17: how many ready backups (any kind) the server keeps; older ones are deleted (the NAS keeps its copies). 0 keeps everything.</summary>
    public int KeepOnServer { get; set; } = 3;

    /// <summary>B16: how often the scheduler looks whether a backup is due; the first look is one interval after start.</summary>
    public int ScheduleCheckMinutes { get; set; } = 5;
}
