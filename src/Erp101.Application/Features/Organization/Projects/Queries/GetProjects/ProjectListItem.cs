using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjects;

public sealed record ProjectListItem(
    Guid Id,
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    string? ProgramCode,
    int ProductionQuantity,
    DateOnly DueDate,
    ProjectStatus Status,
    int ModelCount);
