using Erp101.Application.Features.Production.OperationGroups.Common;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Queries.GetNodeOperations;

/// <summary>The component, its lot size (R11), the route's totals and state (R14), its operations by sequence, and its groups (spec 12).</summary>
public sealed record NodeRouteResponse(
    Guid NodeId,
    string NodeCode,
    string NodeName,
    SourcingDecision? Decision,
    decimal LotSize,
    decimal PlannedHours,
    decimal Progress,
    PoolState State,
    IReadOnlyList<OperationResponse> Operations,
    IReadOnlyList<OperationGroupResponse> Groups);
