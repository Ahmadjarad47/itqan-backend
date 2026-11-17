using Erp101.Domain.Bom;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>One component of a demo tree. A null discipline is inherited from the parent (as the front end's seed).</summary>
internal sealed record DemoNode(
    string Name,
    Discipline? Discipline = null,
    decimal Quantity = 1,
    UnitOfMeasure Unit = UnitOfMeasure.Pcs,
    SourcingDecision? Decision = null,
    decimal? Price = null,
    string Description = "")
{
    public IReadOnlyList<DemoNode> Children { get; init; } = [];
}
