using Erp101.Domain.Common;

namespace Erp101.Domain.Bom;

/// <summary>
/// One version of a variable component (spec 13). Numbers run 1, 2, 3 and are never reused (C1); a version that was used in a
/// configuration is retired instead of deleted (C3). The code is derived: <c>&lt;node code&gt;_v&lt;number&gt;</c> (C14).
/// </summary>
public sealed class NodeVersion : AuditableEntity
{
    public const int DescriptionMaxLength = 500;

    private NodeVersion() { }

    private NodeVersion(Guid id) : base(id) { }

    public Guid NodeId { get; private set; }

    public int Number { get; private set; }

    public string Description { get; private set; } = string.Empty;

    /// <summary>The stock card of this version, when it is a bought part (C18). Null when it has none.</summary>
    public Guid? MaterialId { get; private set; }

    public bool Retired { get; private set; }

    public static NodeVersion Create(Guid nodeId, int number, string description, Guid? materialId, Guid? id = null)
    {
        var version = id is { } fixedId ? new NodeVersion(fixedId) : new NodeVersion();
        version.NodeId = nodeId;
        version.Number = number;
        version.Update(description, materialId);
        return version;
    }

    public void Update(string description, Guid? materialId)
    {
        Description = description.Trim();
        MaterialId = materialId;
    }

    public void Retire() => Retired = true;

    public void Restore() => Retired = false;

    /// <summary>C14: <c>ATL144_v2</c>.</summary>
    public static string CodeOf(string nodeCode, int number) => $"{nodeCode}_v{number}";
}
