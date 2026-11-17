namespace Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;

public sealed record HierarchyProgram(Guid Id, string Code, string Name, IReadOnlyList<HierarchyProject> Projects);
