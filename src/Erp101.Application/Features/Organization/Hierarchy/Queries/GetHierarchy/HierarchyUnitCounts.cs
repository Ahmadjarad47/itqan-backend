namespace Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;

/// <summary>How many serial units of a model are in each status.</summary>
public sealed record HierarchyUnitCounts(int Total, int Planned, int InProduction, int Testing, int Delivered);
