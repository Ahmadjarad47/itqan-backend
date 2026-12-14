using System.Text.Json;
using System.Text.Json.Serialization;
using Erp101.Domain.Backups;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// The backups folder (spec 20 §2): per backup, the archive <c>erp101-….tar</c> and its manifest <c>erp101-….json</c>. A backup is a file, not a row,
/// so a restore of the database cannot wipe the list.
/// </summary>
public sealed class BackupStore(IOptions<BackupOptions> options, IHostEnvironment environment, ILogger<BackupStore> logger)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower) },
    };

    private readonly string _directory = Path.GetFullPath(options.Value.Directory, environment.ContentRootPath);

    public string Directory => _directory;

    public string ArchivePath(string name) => Path.Combine(_directory, BackupNaming.ArchiveFile(name));

    public string ManifestPath(string name) => Path.Combine(_directory, BackupNaming.ManifestFile(name));

    public string PartPath(string name) => Path.Combine(_directory, BackupNaming.PartFile(name));

    /// <summary>Where <c>pg_dump</c> writes before the archive is packed, and where a restore unpacks the dump.</summary>
    public string DumpWorkPath(string name, string purpose) => Path.Combine(_directory, $"{name}.{purpose}.dump.tmp");

    public void EnsureDirectory()
    {
        System.IO.Directory.CreateDirectory(_directory);
        if (!OperatingSystem.IsWindows())
        {
            try
            {
                File.SetUnixFileMode(_directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Could not restrict the backups folder {Directory} to its owner", _directory);
            }
        }
    }

    /// <summary>Every readable manifest, newest first. A file that cannot be read is skipped (and logged), not fatal.</summary>
    public async Task<IReadOnlyList<BackupManifest>> ListAsync(CancellationToken cancellationToken)
    {
        if (!System.IO.Directory.Exists(_directory))
        {
            return [];
        }

        var list = new List<BackupManifest>();
        foreach (var file in System.IO.Directory.EnumerateFiles(_directory, BackupNaming.Prefix + "*" + BackupNaming.ManifestExtension))
        {
            if (await TryReadAsync(file, cancellationToken) is { } manifest)
            {
                list.Add(manifest);
            }
        }

        return [.. list.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Name, StringComparer.Ordinal)];
    }

    public async Task<BackupManifest?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        (await ListAsync(cancellationToken)).FirstOrDefault(m => m.Id == id);

    /// <summary>Written to a side file first and moved over the old one, so a reader never sees half a manifest.</summary>
    public async Task SaveAsync(BackupManifest manifest, CancellationToken cancellationToken)
    {
        EnsureDirectory();
        var path = ManifestPath(manifest.Name);
        var side = path + ".tmp";
        await File.WriteAllTextAsync(side, JsonSerializer.Serialize(manifest, Json), cancellationToken);
        File.Move(side, path, overwrite: true);
    }

    public void Delete(string name)
    {
        foreach (var path in new[] { ArchivePath(name), PartPath(name), ManifestPath(name), ManifestPath(name) + ".tmp", DumpWorkPath(name, "backup"), DumpWorkPath(name, "restore") })
        {
            DeleteQuietly(path);
        }
    }

    /// <summary>Removes what an unfinished backup left; the manifest stays (it says <c>failed</c>).</summary>
    public void DeletePartial(string name)
    {
        foreach (var path in new[] { PartPath(name), DumpWorkPath(name, "backup") })
        {
            DeleteQuietly(path);
        }
    }

    public void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not delete {Path}", path);
        }
    }

    public bool NameTaken(string name) => File.Exists(ManifestPath(name)) || File.Exists(ArchivePath(name));

    /// <summary>
    /// B16: when the last scheduled backup that finished well was started. Kept in its own file (<c>schedule.json</c>, not listed as a backup),
    /// so deleting that backup does not make the next one due early. Null when there is none or it cannot be read.
    /// </summary>
    public async Task<DateTimeOffset?> LastScheduledAsync(CancellationToken cancellationToken)
    {
        var path = SchedulePath;
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, useAsync: true);
            return (await JsonSerializer.DeserializeAsync<ScheduleState>(stream, Json, cancellationToken))?.LastScheduledAt;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The backup schedule file {File} cannot be read", path);
            return null;
        }
    }

    /// <summary>B16: remembers <paramref name="at"/> as the start of the last scheduled backup that finished well.</summary>
    public async Task SaveLastScheduledAsync(DateTimeOffset at, CancellationToken cancellationToken)
    {
        EnsureDirectory();
        var path = SchedulePath;
        var side = path + ".tmp";
        await File.WriteAllTextAsync(side, JsonSerializer.Serialize(new ScheduleState(at), Json), cancellationToken);
        File.Move(side, path, overwrite: true);
    }

    private string SchedulePath => Path.Combine(_directory, "schedule.json");

    private sealed record ScheduleState(DateTimeOffset LastScheduledAt);

    /// <summary>The free space of the drive holding the folder (B4, B15).</summary>
    public long FreeBytes()
    {
        EnsureDirectory();
        try
        {
            var root = OperatingSystem.IsWindows() ? Path.GetPathRoot(_directory)! : _directory;
            return new DriveInfo(root).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not read the free space of {Directory}", _directory);
            return long.MaxValue;
        }
    }

    private async Task<BackupManifest?> TryReadAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, useAsync: true);
            return await JsonSerializer.DeserializeAsync<BackupManifest>(stream, Json, cancellationToken);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The backup manifest {File} cannot be read", file);
            return null;
        }
    }
}
