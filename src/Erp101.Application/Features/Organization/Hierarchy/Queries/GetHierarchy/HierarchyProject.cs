using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;

public sealed record HierarchyProject(Guid Id, string Code, string Name, ProjectStatus Status, IReadOnlyList<HierarchyModel> Models);
