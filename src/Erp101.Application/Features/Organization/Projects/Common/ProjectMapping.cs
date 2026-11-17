using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Common;

internal static class ProjectMapping
{
    public static ProjectResponse ToResponse(this Project project) => new(
        project.Id,
        project.Code,
        project.Name,
        project.Customer,
        project.ProgramId,
        project.ProductionQuantity,
        project.DueDate,
        project.Status,
        project.CreatedAt,
        project.Version);
}
