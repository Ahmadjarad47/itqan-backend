using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>A direct child as listed under its parent (the explorer's cards).</summary>
public sealed record BomNodeChild(
    Guid Id,
    string Code,
    string Name,
    Discipline Discipline,
    Guid? OwnerId,
    decimal Quantity,
    UnitOfMeasure Unit,
    SourcingDecision? Decision,
    Guid? ImageId,
    int ChildCount);
