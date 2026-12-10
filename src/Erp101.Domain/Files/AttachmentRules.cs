using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>A1 and A2: which files may be attached, and under what name.</summary>
public static class AttachmentRules
{
    public const int NameMaxLength = 200;
    public const int MaxPerOwner = 100;

    /// <summary>D2: a component's folder (or its top level) holds at most this many files.</summary>
    public const int MaxPerFolder = 100;
    public const long DefaultMaxBytes = 50L * 1024 * 1024;

    /// <summary>I2: a component's picture is at most 2 MB.</summary>
    public const long MaxImageBytes = 2L * 1024 * 1024;

    private static readonly Dictionary<AttachmentKind, string[]> Extensions = new()
    {
        [AttachmentKind.Drawing2d] = ["pdf", "dxf", "dwg"],
        [AttachmentKind.Model3d] = ["step", "stp", "iges", "igs", "sldprt"],
        [AttachmentKind.Quality] = ["pdf", "docx", "xlsx"],
        [AttachmentKind.Document] = ["pdf", "docx", "xlsx", "png", "jpg", "zip"],
        [AttachmentKind.Image] = ["png", "jpg", "jpeg", "webp"],
    };

    private static readonly string[] ImageContentTypes = ["image/png", "image/jpeg", "image/webp"];

    /// <summary>The only types a file is ever served as. Anything else (html, svg, CAD files) is a plain byte stream.</summary>
    private static readonly Dictionary<string, string> ContentTypes = new()
    {
        ["pdf"] = "application/pdf",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ["xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ["png"] = "image/png",
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["webp"] = "image/webp",
    };

    public const string GenericContentType = "application/octet-stream";

    /// <summary>How many first bytes <see cref="DetectImageType"/> needs.</summary>
    public const int ImageHeadLength = 12;

    /// <summary>The type of a file by its extension. The uploader's own claim is never used.</summary>
    public static string ContentTypeFor(string fileName) => ContentTypes.GetValueOrDefault(ExtensionOf(fileName), GenericContentType);

    /// <summary>For a value stored before types were canonical: the allowed picture type before any ';', or null.</summary>
    public static string? CanonicalImageType(string contentType)
    {
        var bare = contentType.Split(';')[0].Trim();
        return ImageContentTypes.FirstOrDefault(t => t.Equals(bare, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The picture type the first bytes really are (png, jpeg or webp), or null.</summary>
    public static string? DetectImageType(ReadOnlySpan<byte> head)
    {
        if (head.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return "image/png";
        }

        if (head.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return "image/jpeg";
        }

        return head.Length >= ImageHeadLength && head.StartsWith("RIFF"u8) && head[8..ImageHeadLength].SequenceEqual("WEBP"u8) ? "image/webp" : null;
    }

    /// <summary>The built-in list of a kind: seeds the stored lists (spec 17) and is the fallback when a kind has none. The picture's list is always this one.</summary>
    public static IReadOnlyList<string> DefaultExtensions(AttachmentKind kind) => Extensions[kind];

    public static IReadOnlyList<string> AllowedExtensions(AttachmentKind kind) => Extensions[kind];

    /// <summary>I2: the size limit of a kind; pictures are capped at <see cref="MaxImageBytes"/> and never exceed the general limit.</summary>
    public static long MaxBytesFor(AttachmentKind kind, long configuredMax) => kind == AttachmentKind.Image ? Math.Min(MaxImageBytes, configuredMax) : configuredMax;

    /// <summary>I1: the picture content types we serve back (no svg, no gif). The whole value must match: no parameters.</summary>
    public static bool IsImageContentType(string contentType) => ImageContentTypes.Contains(contentType.Trim(), StringComparer.OrdinalIgnoreCase);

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

    /// <summary>F3: <paramref name="allowed"/> (the stored list of the kind) replaces the built-in one; null uses the built-in one. A picture always uses its fixed list.</summary>
    public static bool IsAllowed(AttachmentKind kind, string fileName, IReadOnlyCollection<string>? allowed) =>
        kind == AttachmentKind.Image || allowed is null ? IsAllowed(kind, fileName) : allowed.Contains(ExtensionOf(fileName));

    /// <summary>D5: the order in which the kinds of a component file are tried.</summary>
    public static readonly IReadOnlyList<AttachmentKind> InferenceOrder = [AttachmentKind.Drawing2d, AttachmentKind.Model3d, AttachmentKind.Quality, AttachmentKind.Document];

    private static IReadOnlyCollection<string> ListOf(AttachmentKind kind, IReadOnlyDictionary<AttachmentKind, IReadOnlyCollection<string>>? stored) =>
        stored is not null && stored.TryGetValue(kind, out var list) ? list : Extensions[kind];

    /// <summary>D5: the first kind (drawing2d, model3d, quality, document) whose stored list (the built-in one when none is stored) holds the file's extension, or null.</summary>
    public static AttachmentKind? InferKind(string fileName, IReadOnlyDictionary<AttachmentKind, IReadOnlyCollection<string>>? stored)
    {
        var extension = ExtensionOf(fileName);
        foreach (var kind in InferenceOrder)
        {
            if (ListOf(kind, stored).Contains(extension))
            {
                return kind;
            }
        }

        return null;
    }

    /// <summary>D5: every extension a component file may have, whatever its kind.</summary>
    public static IReadOnlyList<string> AllowedForInference(IReadOnlyDictionary<AttachmentKind, IReadOnlyCollection<string>>? stored) =>
        [.. InferenceOrder.SelectMany(k => ListOf(k, stored)).Distinct()];
}
