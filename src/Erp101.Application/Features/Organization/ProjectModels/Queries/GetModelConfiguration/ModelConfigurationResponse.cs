using Erp101.Application.Features.Organization.ProjectModels.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetModelConfiguration;

/// <summary>The product tree frozen into a model (spec 13, C13). Models made by hand have no configuration: <see cref="Items"/> is empty.</summary>
public sealed record ModelConfigurationResponse(
    Guid ModelId, string Code, string Name, string? ConfigurationKey, IReadOnlyList<ModelConfigurationItemResponse> Items);
