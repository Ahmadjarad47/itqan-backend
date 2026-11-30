using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>
/// One page of the make components and their routes' states (R14), by code. The counts and totals follow the project filter,
/// not the state filter.
/// </summary>
public sealed record GetProductionPoolQuery(Guid? ProjectId, PoolState? State, PageRequest Page) : IQuery<ProductionPoolResponse>;
