using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Lines.Queries.GetLines;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Lines.GetLines;

internal sealed class GetLinesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production/lines", async (ISender sender, CancellationToken ct) => (await sender.Send(new GetLinesQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Lines)
            .WithSummary("خطوط الإنتاج")
            .WithDescription("مرتّبة بالرمز، مع عدد المحطات بكل خط.");
}
