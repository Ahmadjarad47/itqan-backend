using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Organization.ProjectModels.Common;

/// <summary>One component of a model's frozen tree (spec 13, C13). <see cref="ParentNodeId"/> is null for the end product.</summary>
public sealed record ModelConfigurationItemResponse(
    Guid? NodeId,
    Guid? ParentNodeId,
    string Code,
    string Name,
    decimal Quantity,
    UnitOfMeasure Unit,
    int? VersionNumber,
    string? VersionCode);
