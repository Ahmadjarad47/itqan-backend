using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.Projects.Common;

internal static class ProjectMapping
{
    public static ProjectResponse ToResponse(this Project project, Guid? rootNodeId, string? sourceCode = null) => new(
        project.Id,
        project.Code,
        project.Name,
        project.Customer,
        project.ProgramId,
        project.ProductionQuantity,
        project.DueDate,
        project.Status,
        rootNodeId,
        project.CreatedAt,
        project.Version,
        project.Kind,
        project.SourceProjectId,
        sourceCode,
        project.CopyNumber);
}
