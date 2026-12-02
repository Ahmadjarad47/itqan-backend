namespace Erp101.Api.Endpoints.Production.OperationGroups.CreateOperationGroup;

public sealed record CreateOperationGroupRequest(IReadOnlyList<Guid>? OperationIds, decimal UnitCost);
