using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>Every make component and its route's state (R14). The counts follow the project filter, not the state filter.</summary>
public sealed record GetProductionPoolQuery(Guid? ProjectId, PoolState? State) : IQuery<ProductionPoolResponse>;
