using System.Globalization;
using System.Text.RegularExpressions;

namespace Erp101.Domain.Backups;

/// <summary>The names of the backup files (spec 20 §2): <c>erp101-yyyyMMdd-HHmmss</c> with the extension <c>.tar</c> (archive) or <c>.json</c> (manifest).</summary>
public static partial class BackupNaming
{
    public const string Prefix = "erp101-";
    public const string ArchiveExtension = ".tar";
    public const string ManifestExtension = ".json";
    public const string PartExtension = ".part";

    private const string Stamp = "yyyyMMdd-HHmmss";

    public static string NameAt(DateTimeOffset moment) => Prefix + moment.UtcDateTime.ToString(Stamp, CultureInfo.InvariantCulture);

    /// <summary>The first name at or after <paramref name="moment"/> (one second apart) that <paramref name="taken"/> does not refuse.</summary>
    public static string UniqueNameAt(DateTimeOffset moment, Func<string, bool> taken)
    {
        var name = NameAt(moment);
        while (taken(name))
        {
            moment = moment.AddSeconds(1);
            name = NameAt(moment);
        }

        return name;
    }

    public static bool IsValidName(string? name) => name is not null && NamePattern().IsMatch(name);

    public static string ArchiveFile(string name) => name + ArchiveExtension;

    public static string ManifestFile(string name) => name + ManifestExtension;

    public static string PartFile(string name) => ArchiveFile(name) + PartExtension;

    /// <summary>The archive's entry names.</summary>
    public static class Entries
    {
        public const string Manifest = "manifest.json";
        public const string Database = "database.dump";
        public const string FilesFolder = "files/";
    }

    [GeneratedRegex(@"^erp101-\d{8}-\d{6}$")]
    private static partial Regex NamePattern();
}
