using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>D1 and D3: folder names, depth and the shape of the tree. Pure functions over a map of folder id to parent id.</summary>
public static class FolderRules
{
    public const int NameMaxLength = 120;
    public const int MaxDepth = 10;
    public const int MaxPerOwner = 300;

    /// <summary>D10: components per summary request.</summary>
    public const int MaxSummaryIds = 200;

    private const string ForbiddenCharacters = "/\\:*?\"<>|";

    /// <summary>D1: the name trimmed, or <see cref="FolderErrors.InvalidName"/>.</summary>
    public static Result<string> CleanName(string? name)
    {
        var cleaned = (name ?? string.Empty).Trim();
        return cleaned.Length is 0 or > NameMaxLength || cleaned.Any(c => ForbiddenCharacters.Contains(c) || char.IsControl(c))
            ? FolderErrors.InvalidName
            : cleaned;
    }

    /// <summary>D1: sibling names are compared ignoring case.</summary>
    public static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>The depth of a folder: a top-level folder is 1, none (the top level) is 0.</summary>
    public static int DepthOf(Guid? folderId, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        var depth = 0;
        var current = folderId;
        while (current is { } id && parents.TryGetValue(id, out var parent) && depth <= parents.Count)
        {
            depth++;
            current = parent;
        }

        return depth;
    }

    /// <summary>The folder and all its sub-folders, the folder first.</summary>
    public static IReadOnlyList<Guid> SubtreeOf(Guid folderId, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        var result = new List<Guid> { folderId };
        for (var i = 0; i < result.Count; i++)
        {
            result.AddRange(parents.Where(p => p.Value == result[i]).Select(p => p.Key));
        }

        return result;
    }

    /// <summary>How many levels the folder and its sub-folders take (a folder with no sub-folders is 1).</summary>
    public static int HeightOf(Guid folderId, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        var subtree = SubtreeOf(folderId, parents);
        return subtree.Max(id => DepthOf(id, parents)) - DepthOf(folderId, parents) + 1;
    }

    /// <summary>D3: moving <paramref name="folderId"/> under <paramref name="newParentId"/> would put it inside itself.</summary>
    public static bool WouldCycle(Guid folderId, Guid? newParentId, IReadOnlyDictionary<Guid, Guid?> parents) =>
        newParentId is { } parent && SubtreeOf(folderId, parents).Contains(parent);

    /// <summary>D1: moving the folder under <paramref name="newParentId"/> must keep the deepest sub-folder within <see cref="MaxDepth"/>.</summary>
    public static bool FitsDepth(Guid folderId, Guid? newParentId, IReadOnlyDictionary<Guid, Guid?> parents) =>
        DepthOf(newParentId, parents) + HeightOf(folderId, parents) <= MaxDepth;
}
