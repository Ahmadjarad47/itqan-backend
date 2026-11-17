using Erp101.Domain.Bom;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>A component's route with what its rules need: the component, its project tree and production quantity.</summary>
internal sealed record RouteContext(BomNode Node, BomTree Tree, int ProductionQuantity, IReadOnlyList<RoutingOperation> Route)
{
    /// <summary>R11: units of this component to make for the whole project.</summary>
    public decimal LotSize => ProductionQuantity * Tree.QuantityPerEndProduct(Node.Id);
}
