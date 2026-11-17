using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;

/// <summary>
/// The whole tree for the hierarchy chart: company → programs → projects → models (with unit counts),
/// plus the projects that are not under any program.
/// </summary>
public sealed record GetHierarchyQuery : IQuery<HierarchyResponse>;
