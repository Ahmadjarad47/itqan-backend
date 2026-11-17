using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Common;

/// <summary>One project. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record ProjectResponse(
    Guid Id,
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate,
    ProjectStatus Status,
    DateTimeOffset CreatedAt,
    uint Version);
