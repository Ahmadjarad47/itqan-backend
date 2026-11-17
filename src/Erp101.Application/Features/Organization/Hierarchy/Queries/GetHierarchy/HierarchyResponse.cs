namespace Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;

public sealed record HierarchyResponse(
    HierarchyCompany Company,
    IReadOnlyList<HierarchyProgram> Programs,
    IReadOnlyList<HierarchyProject> UnassignedProjects);
