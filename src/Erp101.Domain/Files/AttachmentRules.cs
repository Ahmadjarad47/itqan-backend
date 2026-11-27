using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>A1 and A2: which files may be attached, and under what name.</summary>
public static class AttachmentRules
{
    public const int NameMaxLength = 200;
    public const int MaxPerOwner = 100;
    public const long DefaultMaxBytes = 50L * 1024 * 1024;

    private static readonly Dictionary<AttachmentKind, string[]> Extensions = new()
    {
        [AttachmentKind.Drawing2d] = ["pdf", "dxf", "dwg"],
        [AttachmentKind.Model3d] = ["step", "stp", "iges", "igs", "sldprt"],
        [AttachmentKind.Quality] = ["pdf", "docx", "xlsx"],
        [AttachmentKind.Document] = ["pdf", "docx", "xlsx", "png", "jpg", "zip"],
    };

    public static IReadOnlyList<string> AllowedExtensions(AttachmentKind kind) => Extensions[kind];

    /// <summary>The name trimmed, or an error when it is empty, too long, or holds a path separator or a control character (A2).</summary>
    public static Result<string> CleanName(string fileName)
    {
        var name = fileName.Trim();
        return name.Length is 0 or > NameMaxLength || name.Any(c => c is '/' or '\\' || char.IsControl(c)) || name is "." or ".."
            ? FileErrors.InvalidName
            : name;
    }

    /// <summary>The lower-case extension without its dot ("" when there is none).</summary>
    public static string ExtensionOf(string fileName)
    {
        var dot = fileName.LastIndexOf('.');
        return dot < 0 ? string.Empty : fileName[(dot + 1)..].ToLowerInvariant();
    }

    public static bool IsAllowed(AttachmentKind kind, string fileName) => Extensions[kind].Contains(ExtensionOf(fileName));
}
