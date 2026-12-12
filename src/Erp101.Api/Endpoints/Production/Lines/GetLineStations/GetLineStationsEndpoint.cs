using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Lines.Queries.GetLineStations;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Lines.GetLineStations;

internal sealed class GetLineStationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production/lines/{id:guid}/stations", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetLineStationsQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Lines)
            .WithSummary("محطات خط الإنتاج مع عملياتها")
            .WithDescription("المحطات مرتّبة بالرمز، لكل محطة سعرها اليوم وعملياتها بالترتيب (part 21). لبناء مسار مكوّن من الخط.");
}
