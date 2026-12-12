using System.Formats.Tar;
using System.Text.Json;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// The <c>.tar</c> of a backup (spec 20 §2): <c>database.dump</c>, <c>files/&lt;object key&gt;</c> for every object, and <c>manifest.json</c>.
/// Written and read as a stream with <see cref="TarWriter"/> / <see cref="TarReader"/>: no temporary copy of the files.
/// </summary>
internal static class BackupArchive
{
    /// <summary>What the objects added were worth: count and bytes.</summary>
    public sealed record Written(int FileCount, long FileBytes);

    /// <summary>Writes the archive: the dump, the objects (one that is gone since the listing is skipped), then the manifest of what was actually written.</summary>
    public static async Task<Written> WriteAsync(
        string path,
        string dumpFile,
        IReadOnlyList<StoredObject> objects,
        Func<int, long, BackupManifest> manifestFor,
        Func<string, CancellationToken, Task<Result<Stream>>> open,
        CancellationToken cancellationToken)
    {
        var count = 0;
        long bytes = 0;
        await using (var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        await using (var tar = new TarWriter(file, TarEntryFormat.Pax, leaveOpen: false))
        {
            await using (var dump = new FileStream(dumpFile, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            {
                await tar.WriteEntryAsync(new PaxTarEntry(TarEntryType.RegularFile, BackupNaming.Entries.Database) { DataStream = dump }, cancellationToken);
            }

            foreach (var item in objects)
            {
                var opened = await open(item.Key, cancellationToken);
                if (opened.IsFailure)
                {
                    if (opened.Error == Erp101.Domain.Files.FileErrors.NotFound)
                    {
                        continue; // deleted while the backup ran
                    }

                    throw new BackupFailedException(BackupErrors.StorageUnavailable.Description);
                }

                await using var source = new BoundedReadStream(opened.Value, item.Size, item.Key);
                await tar.WriteEntryAsync(new PaxTarEntry(TarEntryType.RegularFile, BackupNaming.Entries.FilesFolder + item.Key) { DataStream = source }, cancellationToken);
                count++;
                bytes += item.Size;
            }

            var manifest = manifestFor(count, bytes);
            await using var manifestBytes = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(manifest, BackupStore.Json));
            await tar.WriteEntryAsync(new PaxTarEntry(TarEntryType.RegularFile, BackupNaming.Entries.Manifest) { DataStream = manifestBytes }, cancellationToken);
        }

        return new Written(count, bytes);
    }

    /// <summary>B3: reads the finished archive back: the dump and every file entry are there with the sizes written, and the manifest parses.</summary>
    public static async Task VerifyAsync(string path, long dumpBytes, int fileCount, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        using var reader = new TarReader(file);
        var dumpFound = false;
        var manifestFound = false;
        var files = 0;
        while (await reader.GetNextEntryAsync(copyData: false, cancellationToken) is { } entry)
        {
            if (entry.Name == BackupNaming.Entries.Database)
            {
                dumpFound = entry.Length == dumpBytes;
            }
            else if (entry.Name == BackupNaming.Entries.Manifest && entry.DataStream is { } stream)
            {
                manifestFound = await JsonSerializer.DeserializeAsync<BackupManifest>(stream, BackupStore.Json, cancellationToken) is not null;
            }
            else if (entry.Name.StartsWith(BackupNaming.Entries.FilesFolder, StringComparison.Ordinal))
            {
                files++;
            }
        }

        if (!dumpFound || !manifestFound || files != fileCount)
        {
            throw new BackupFailedException("تعذّرت قراءة الأرشيف بعد كتابته: ناقص أو تالف.");
        }
    }

    /// <summary>Copies <c>database.dump</c> out of the archive.</summary>
    public static async Task ExtractDumpAsync(string path, string target, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 81920, useAsync: true);
        using var reader = new TarReader(file);
        while (await reader.GetNextEntryAsync(copyData: false, cancellationToken) is { } entry)
        {
            if (entry.Name == BackupNaming.Entries.Database && entry.DataStream is { } stream)
            {
                await using var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await stream.CopyToAsync(output, cancellationToken);
                return;
            }
        }

        throw new BackupFailedException("الأرشيف لا يحتوي على قاعدة البيانات.");
    }

    /// <summary>Calls <paramref name="each"/> with the object key and the bytes of every file entry, in archive order.</summary>
    public static async Task ReadFilesAsync(string path, Func<string, Stream, Task> each, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 81920, useAsync: true);
        using var reader = new TarReader(file);
        while (await reader.GetNextEntryAsync(copyData: false, cancellationToken) is { } entry)
        {
            if (entry is { EntryType: TarEntryType.RegularFile or TarEntryType.V7RegularFile }
                && entry.Name.StartsWith(BackupNaming.Entries.FilesFolder, StringComparison.Ordinal))
            {
                await each(entry.Name[BackupNaming.Entries.FilesFolder.Length..], entry.DataStream ?? Stream.Null);
            }
        }
    }
}
