using Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

namespace Erp101.Api.Endpoints.Bom.Costing.SimulateProjectCosting;

public sealed record SimulateProjectCostingRequest(IReadOnlyList<MaterialPrice>? MaterialPrices);
