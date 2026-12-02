using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetProjectItems;

/// <summary>The project's components as a flat table, in tree order (projects.view).</summary>
public sealed record GetProjectItemsQuery(Guid ProjectId) : IQuery<IReadOnlyList<ProjectItemResponse>>;
