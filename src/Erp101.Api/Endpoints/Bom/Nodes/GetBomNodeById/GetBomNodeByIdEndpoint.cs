using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Bom.Nodes.Queries.GetBomNodeById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Bom.Nodes.GetBomNodeById;

internal sealed class GetBomNodeByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("nodes/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetBomNodeByIdQuery(id), ct)).ToETagResult(response, n => n.Version))
            .RequireAuthorization($"{Permissions.ProjectsView}|{Permissions.ProductionView}") // production reads the product it routes
            .WithTags(BomTags.Nodes)
            .WithSummary("مكوّن واحد (يرجع ETag)")
            .WithDescription("مع path (من الجذر لعنده) وchildren (الأبناء المباشرين) وlevel وlevelTitle وquantityPerEndProduct.");
}
