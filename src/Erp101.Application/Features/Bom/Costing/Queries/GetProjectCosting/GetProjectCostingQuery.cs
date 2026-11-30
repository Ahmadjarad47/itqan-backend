using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

/// <summary>
/// The cost and progress of every component of one project. <paramref name="MaterialPrices"/> replaces unit costs for a what-if
/// calculation; nothing is saved.
/// </summary>
public sealed record GetProjectCostingQuery(Guid ProjectId, IReadOnlyList<MaterialPrice> MaterialPrices) : IQuery<ProjectCostingResponse>;
