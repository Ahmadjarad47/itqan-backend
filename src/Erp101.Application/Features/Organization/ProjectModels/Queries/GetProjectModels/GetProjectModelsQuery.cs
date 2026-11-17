using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetProjectModels;

/// <summary>The models of one project, by code, each with its units.</summary>
public sealed record GetProjectModelsQuery(Guid ProjectId) : IQuery<IReadOnlyList<ProjectModelResponse>>;
