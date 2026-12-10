using System.Text.RegularExpressions;
using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>
/// The extensions an administrator allows for one attachment kind (spec 17). One row per kind except <see cref="AttachmentKind.Image"/>,
/// which keeps its fixed rules. Rule numbers refer to docs/modules/17-file-types.md §4.
/// </summary>
public sealed partial class FileTypeRule : AuditableEntity
{
    public const int MaxExtensions = 50;
    public const int ExtensionMaxLength = 15;

    private FileTypeRule() { }

    private FileTypeRule(Guid id) : base(id) { }

    public AttachmentKind Kind { get; private set; }

    /// <summary>Lower case, no dot, no duplicates.</summary>
    public IReadOnlyList<string> Extensions { get; private set; } = [];

    /// <summary><paramref name="id"/> is fixed by the seed migration and by tests.</summary>
    public static Result<FileTypeRule> Create(AttachmentKind kind, IEnumerable<string> extensions, Guid? id = null)
    {
        if (kind == AttachmentKind.Image)
        {
            return FileTypeErrors.NotFound;
        }

        var normalised = Normalize(extensions);
        if (normalised.IsFailure)
        {
            return normalised.Error;
        }

        var rule = id is { } fixedId ? new FileTypeRule(fixedId) : new FileTypeRule();
        rule.Kind = kind;
        rule.Extensions = normalised.Value;
        return rule;
    }

    /// <summary>F1 and F2.</summary>
    public Result Update(IEnumerable<string> extensions)
    {
        var normalised = Normalize(extensions);
        if (normalised.IsFailure)
        {
            return normalised.Error;
        }

        Extensions = normalised.Value;
        return Result.Success();
    }

    /// <summary>F1: trim, lower-case, drop a leading dot, then <c>^[a-z0-9]{1,15}$</c>. F2: 1 to 50 items, duplicates dropped (first kept, order kept).</summary>
    public static Result<IReadOnlyList<string>> Normalize(IEnumerable<string> extensions)
    {
        var result = new List<string>();
        foreach (var raw in extensions)
        {
            var value = (raw ?? string.Empty).Trim().ToLowerInvariant();
            if (value.StartsWith('.'))
            {
                value = value[1..];
            }

            if (!ExtensionPattern().IsMatch(value))
            {
                return FileTypeErrors.InvalidExtension(raw ?? string.Empty);
            }

            if (!result.Contains(value))
            {
                result.Add(value);
            }
        }

        if (result.Count == 0)
        {
            return FileTypeErrors.Empty;
        }

        if (result.Count > MaxExtensions)
        {
            return FileTypeErrors.TooMany;
        }

        return result;
    }

    [GeneratedRegex("^[a-z0-9]{1,15}$")]
    private static partial Regex ExtensionPattern();
}
