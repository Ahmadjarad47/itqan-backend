using Erp101.Domain.Bom;

namespace Erp101.Domain.Organization;

/// <summary>
/// One component of a model's frozen product tree (spec 13, C13): its code, name and quantity as they were when the configuration was made,
/// and the version chosen for it. Later edits of the tree never change it. The ids are plain values (no foreign keys), so deleting a
/// component or a version from the tree leaves the frozen copy as it was.
/// </summary>
public sealed class ModelConfigurationItem
{
    private ModelConfigurationItem() { }

    public ModelConfigurationItem(
        Guid modelId, Guid? nodeId, Guid? parentNodeId, string nodeCode, string nodeName, decimal quantity, UnitOfMeasure unit,
        Guid? versionId, int? versionNumber)
    {
        Id = Guid.CreateVersion7();
        ModelId = modelId;
        NodeId = nodeId;
        ParentNodeId = parentNodeId;
        NodeCode = nodeCode;
        NodeName = nodeName;
        Quantity = quantity;
        Unit = unit;
        VersionId = versionId;
        VersionNumber = versionNumber;
    }

    public Guid Id { get; private set; }

    public Guid ModelId { get; private set; }

    public Guid? NodeId { get; private set; }

    public Guid? ParentNodeId { get; private set; }

    public string NodeCode { get; private set; } = string.Empty;

    public string NodeName { get; private set; } = string.Empty;

    /// <summary>Per unit of the parent.</summary>
    public decimal Quantity { get; private set; }

    public UnitOfMeasure Unit { get; private set; }

    public Guid? VersionId { get; private set; }

    public int? VersionNumber { get; private set; }
}
