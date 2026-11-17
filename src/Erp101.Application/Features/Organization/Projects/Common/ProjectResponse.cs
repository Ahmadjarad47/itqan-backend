using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Common;

/// <summary>One project. <see cref="RootNodeId"/> is its product tree's level 0 node. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record ProjectResponse(
    Guid Id,
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate,
    ProjectStatus Status,
    Guid? RootNodeId,
    DateTimeOffset CreatedAt,
    uint Version);
