namespace Erp101.Application.Features.Organization.ProjectModels.Common;

/// <summary>A model with its units, by number. <see cref="Version"/> is the ETag of the model and of every unit change.</summary>
public sealed record ProjectModelResponse(
    Guid Id,
    Guid ProjectId,
    string Code,
    string Name,
    string Description,
    IReadOnlyList<SerialUnitResponse> Units,
    uint Version);
