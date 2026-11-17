namespace Erp101.Api.Endpoints.Organization.Projects.CreateProject;

public sealed record CreateProjectRequest(
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate);
