using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Operations.Queries.GetNodeOperations;

/// <summary>A component's manufacturing route (the routing editor).</summary>
public sealed record GetNodeOperationsQuery(Guid NodeId) : IQuery<NodeRouteResponse>;
