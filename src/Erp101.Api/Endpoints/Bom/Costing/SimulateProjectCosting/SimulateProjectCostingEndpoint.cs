using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Costing.SimulateProjectCosting;

internal sealed class SimulateProjectCostingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("projects/{projectId:guid}/costing/simulate", async (
                    Guid projectId, SimulateProjectCostingRequest request, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetProjectCostingQuery(projectId, request.MaterialPrices ?? []), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView, Permissions.CostingSimulate)
            .WithTags(CostingTags.Costing)
            .WithSummary("محاكاة أسعار المواد الخام")
            .WithDescription("يعيد حساب التكلفة بالأسعار المرسلة دون حفظ أي شيء.");
}
