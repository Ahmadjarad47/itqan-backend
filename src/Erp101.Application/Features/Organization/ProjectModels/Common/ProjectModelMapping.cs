using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Organization.ProjectModels.Common;

internal static class ProjectModelMapping
{
    public static ProjectModelResponse ToResponse(this ProjectModel model) => new(
        model.Id,
        model.ProjectId,
        model.Code,
        model.Name,
        model.Description,
        [.. model.Units.OrderBy(u => u.Number).Select(u => new SerialUnitResponse(u.Id, u.Serial, u.Number, u.Status, u.Note, u.ProductionOrderId))],
        model.Version);
}
