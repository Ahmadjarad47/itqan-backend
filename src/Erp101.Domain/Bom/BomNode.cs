using System.Text.Json;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Domain.Bom;

/// <summary>
/// A component in a project's product tree (parent-child, any depth). The level is not stored: it is the
/// node's depth (<see cref="BomTree"/>). Each node is its own record with its own version (ETag), so two
/// people editing different components of the same tree never conflict.
/// </summary>
public sealed class BomNode : AuditableEntity, ICustomizable
{
    public const int CodeMaxLength = 40;
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    private readonly List<NodeMaterial> _materials = [];

    private BomNode() { }

    private BomNode(Guid id) : base(id) { }

    /// <summary>Custom field values keyed by definition id (spec 08).</summary>
    public IReadOnlyDictionary<string, JsonElement> CustomFields { get; private set; } = CustomFieldValues.None;

    public void SetCustomFields(IReadOnlyDictionary<string, JsonElement> values) => CustomFields = values;

    public Guid ProjectId { get; private set; }

    /// <summary>Raw materials the component uses directly (spec 05b). Changes bump <see cref="MaterialsRevision"/>.</summary>
    public IReadOnlyCollection<NodeMaterial> Materials => _materials.AsReadOnly();

    public int MaterialsRevision { get; private set; }

    /// <summary>Spec 05b, P6: replaces the list; one entry per card. The cards are checked by the handler.</summary>
    public void SetMaterials(IEnumerable<(Guid MaterialId, decimal Quantity)> materials)
    {
        var replacement = materials.Select(m => new NodeMaterial(Id, m.MaterialId, m.Quantity)).ToList();
        if (replacement.Select(m => m.MaterialId).Distinct().Count() != replacement.Count)
        {
            throw new ArgumentException("A material appears more than once (P6).", nameof(materials));
        }

        _materials.Clear();
        _materials.AddRange(replacement);
        MaterialsRevision++;
    }

    /// <summary>Null for the project's root (level 0, the end product).</summary>
    public Guid? ParentId { get; private set; }

    /// <summary>Unique across the system (B4), e.g. ATL-2.3.1.</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public Discipline Discipline { get; private set; }

    /// <summary>Employee responsible for the component.</summary>
    public Guid? OwnerId { get; private set; }

    /// <summary>Units used inside one unit of the parent, greater than zero (B6).</summary>
    public decimal Quantity { get; private set; }

    public UnitOfMeasure Unit { get; private set; }

    /// <summary>Null until someone decides make or buy.</summary>
    public SourcingDecision? Decision { get; private set; }

    /// <summary>Price of one bought unit, used by the cost roll-up (B8).</summary>
    public decimal? PurchaseUnitPrice { get; private set; }

    /// <summary>The component's picture: an <c>image</c> attachment of this node (spec 10). Null when it has none.</summary>
    public Guid? ImageId { get; private set; }

    /// <summary>Spec 10, I4: points the component at its (new) picture. The attachment row is the handler's.</summary>
    public void SetImage(Guid imageId) => ImageId = imageId;

    /// <summary>Spec 10, I5.</summary>
    public void ClearImage() => ImageId = null;

    /// <summary>Spec 13: fixed, variable, or null while nobody classified it.</summary>
    public NodeVariability? Variability { get; private set; }

    /// <summary>Why it is fixed or variable.</summary>
    public IReadOnlyList<VariabilityCriterion> Criteria { get; private set; } = [];

    public string VariabilityNote { get; private set; } = string.Empty;

    /// <summary>C4: influencer, affected, or both.</summary>
    public InfluenceRole? InfluenceRole { get; private set; }

    /// <summary>C4: the node can be the influencer end of a relation.</summary>
    public bool CanInfluence => InfluenceRole is Bom.InfluenceRole.Influencer or Bom.InfluenceRole.Both;

    /// <summary>C4: the node can be the affected end of a relation.</summary>
    public bool CanBeAffected => InfluenceRole is Bom.InfluenceRole.Affected or Bom.InfluenceRole.Both;

    public const int NoteMaxLength = 500;

    /// <summary>Spec 13: sets the classification. The checks that need other rows (C2, C4) are the handler's.</summary>
    public void Classify(NodeVariability? variability, IEnumerable<VariabilityCriterion> criteria, string note, InfluenceRole? role)
    {
        Variability = variability;
        Criteria = [.. criteria.Distinct().Order()];
        VariabilityNote = note.Trim();
        InfluenceRole = role;
    }

    public bool IsVariable => Variability == NodeVariability.Variable;

    /// <summary>Spec 19, K1: the version the component is built with by default. Null for a fixed or unclassified component.</summary>
    public Guid? CurrentVersionId { get; private set; }

    /// <summary>K1: the caller has loaded the version; it must be an active version of this variable component.</summary>
    public Result SetCurrentVersion(NodeVersion version)
    {
        if (!IsVariable)
        {
            return VersioningErrors.NotVariable;
        }

        if (version.NodeId != Id || version.Retired)
        {
            return VersioningErrors.NotCurrentCandidate;
        }

        CurrentVersionId = version.Id;
        return Result.Success();
    }

    /// <summary>K1: going back to fixed clears it.</summary>
    public void ClearCurrentVersion() => CurrentVersionId = null;

    /// <summary>
    /// K1: brings the current version in line with the component's classification and versions. A fixed component has none; a variable one
    /// keeps its current version while that is still one of its active versions, otherwise the highest-numbered active version takes over
    /// (becoming variable, retiring or deleting the current one). Call it after the versions were changed in memory.
    /// </summary>
    public void EnsureCurrentVersion(IEnumerable<NodeVersion> versions)
    {
        if (!IsVariable)
        {
            CurrentVersionId = null;
            return;
        }

        var active = versions.Where(v => v.NodeId == Id && !v.Retired).ToList();
        if (CurrentVersionId is { } current && active.Exists(v => v.Id == current))
        {
            return;
        }

        CurrentVersionId = active.OrderByDescending(v => v.Number).FirstOrDefault()?.Id;
    }

    public bool IsRoot => ParentId is null;

    /// <summary>
    /// B1: the end product, created together with its project: same code, quantity 1, pieces, decided as make.
    /// <paramref name="id"/> is only given by the seed and the data backfill.
    /// </summary>
    public static BomNode CreateRoot(Guid projectId, string code, string name, string description, Discipline discipline, Guid? id = null)
    {
        var node = id is { } fixedId ? new BomNode(fixedId) : new BomNode();
        node.ProjectId = projectId;
        node.Update(code, name, description, discipline, ownerId: null, quantity: 1, UnitOfMeasure.Pcs);
        node.Decision = SourcingDecision.Make;
        return node;
    }

    /// <summary>B9: a child always belongs to its parent's project. It starts without a decision.</summary>
    public static BomNode CreateChild(
        BomNode parent,
        string code,
        string name,
        string description,
        Discipline discipline,
        Guid? ownerId,
        decimal quantity,
        UnitOfMeasure unit,
        Guid? id = null)
    {
        var node = id is { } fixedId ? new BomNode(fixedId) : new BomNode();
        node.ProjectId = parent.ProjectId;
        node.ParentId = parent.Id;
        node.Update(code, name, description, discipline, ownerId, quantity, unit);
        return node;
    }

    /// <summary>
    /// Spec 19, T4: a copy of <paramref name="source"/> in another project, under <paramref name="parentId"/> (null for the root). Fields, materials,
    /// custom fields and classification are copied; the make or buy decision is set without its event (a copy opens no purchase request, T5).
    /// The picture and the current version point at copied rows and are set by the caller once those exist.
    /// </summary>
    public static BomNode CopyOf(BomNode source, Guid projectId, Guid? parentId, string code, string name)
    {
        var node = new BomNode { ProjectId = projectId, ParentId = parentId };
        node.Update(code, name, source.Description, source.Discipline, source.OwnerId, source.Quantity, source.Unit);
        node.Decision = source.Decision;
        node.PurchaseUnitPrice = source.PurchaseUnitPrice;
        node.CustomFields = source.CustomFields;
        node.Classify(source.Variability, source.Criteria, source.VariabilityNote, source.InfluenceRole);
        if (source._materials.Count > 0)
        {
            node.SetMaterials(source._materials.Select(m => (m.MaterialId, m.Quantity)));
        }

        return node;
    }

    /// <summary>The parent never changes (B10).</summary>
    public void Update(string code, string name, string description, Discipline discipline, Guid? ownerId, decimal quantity, UnitOfMeasure unit)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        Code = code.Trim();
        Name = name.Trim();
        Description = description.Trim();
        Discipline = discipline;
        OwnerId = ownerId;
        Quantity = quantity;
        Unit = unit;
    }

    /// <summary>Raises <see cref="SourcingDecided"/> when the decision actually changes.</summary>
    public void Decide(SourcingDecision? decision, decimal? purchaseUnitPrice)
    {
        if (purchaseUnitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(purchaseUnitPrice), "Purchase unit price cannot be negative.");
        }

        var previous = Decision;
        Decision = decision;
        PurchaseUnitPrice = purchaseUnitPrice;
        if (previous != decision)
        {
            RaiseDomainEvent(new SourcingDecided(Id, previous, decision));
        }
    }

    /// <summary>B2: the root goes only with its project.</summary>
    public Result EnsureDeletable() => IsRoot ? BomNodeErrors.RootNotDeletable : Result.Success();
}
