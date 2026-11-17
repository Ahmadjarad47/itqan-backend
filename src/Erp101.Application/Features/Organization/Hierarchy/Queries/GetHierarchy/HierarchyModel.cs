namespace Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;

public sealed record HierarchyModel(Guid Id, string Code, string Name, HierarchyUnitCounts Units);
