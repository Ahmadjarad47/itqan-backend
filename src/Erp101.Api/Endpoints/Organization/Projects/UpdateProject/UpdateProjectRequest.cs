using Erp101.Domain.Organization;

namespace Erp101.Api.Endpoints.Organization.Projects.UpdateProject;

public sealed record UpdateProjectRequest(
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate,
    ProjectStatus Status);
