using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Queries.GetProjectTree;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.GetProjectTree;

internal sealed class GetProjectTreeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{projectId:guid}/tree", async (Guid projectId, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetProjectTreeQuery(projectId), ct)).ToHttpResult())
            .RequireAuthorization($"{Permissions.ProjectsView}|{Permissions.ProductionView}") // production reads the product it routes
            .WithTags(BomTags.Nodes)
            .WithSummary("شجرة المنتج كاملة لمشروع")
            .WithDescription("قائمة مسطّحة مرتّبة عمقاً أولاً (الإخوة بالرمز). كل عنصر فيه parentId وlevel وchildCount وquantityPerEndProduct. "
                + "levels = عدد المستويات مع الجذر.");
}
