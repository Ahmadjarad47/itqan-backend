using Erp101.Domain.Bom;

namespace Erp101.Api.Endpoints.Organization.Projects.CreateProject;

/// <summary><see cref="Discipline"/> (default mechanical) and <see cref="Description"/> belong to the product tree's root.</summary>
public sealed record CreateProjectRequest(
    string Code,
    string Name,
    string Customer,
    Guid? ProgramId,
    int ProductionQuantity,
    DateOnly DueDate,
    Discipline? Discipline = null,
    string? Description = null);
