using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetModelConfiguration;

/// <summary>The frozen tree of a model (projects.view).</summary>
public sealed record GetModelConfigurationQuery(Guid ModelId) : IQuery<ModelConfigurationResponse>;
