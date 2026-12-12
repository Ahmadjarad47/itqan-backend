using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Costing.GetProjectCosting;

internal sealed class GetProjectCostingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{projectId:guid}/costing", async (Guid projectId, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetProjectCostingQuery(projectId, []), ct)).ToHttpResult())
            .RequireAuthorization($"{Permissions.ProjectsView}|{Permissions.ProductionView}") // production reads the product it routes
            .WithTags(CostingTags.Costing)
            .WithSummary("التكلفة التراكمية والتقدم لكل مكونات المشروع")
            .WithDescription("الشجرة كاملة بالترتيب، مع تكلفة وتقدم كل مكون وكل عملية. القيم المالية null بدون costing.view. "
                + "missingPrices: مكونات الشراء اللي ما إلها مواد معيّنة من المستودع أو إلها مادة بلا سعر، وطالما ليست فارغة فالتكلفة ناقصة.");
}
