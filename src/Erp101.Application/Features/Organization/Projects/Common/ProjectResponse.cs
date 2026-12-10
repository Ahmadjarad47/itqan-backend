using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Common;

/// <summary>One project. <see cref="RootNodeId"/> is its product tree's level 0 node. <see cref="Version"/> is sent as the ETag. Spec 19: <see cref="Kind"/> is template or production; a copy remembers its template (<see cref="SourceProjectId"/>, <see cref="SourceCode"/>) and its <see cref="CopyNumber"/>.</summary>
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
    uint Version,
    ProjectKind Kind = ProjectKind.Template,
    Guid? SourceProjectId = null,
    string? SourceCode = null,
    int? CopyNumber = null);
