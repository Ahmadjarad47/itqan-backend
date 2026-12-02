using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Lines.Commands.CreateLine;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Lines.CreateLine;

internal sealed class CreateLineEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("production/lines", async (CreateLineRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateLineCommand(r.Code, r.Name), ct))
                    .ToCreatedETagResult(response, l => l.Version, l => $"/api/v1/production/lines/{l.Id}"))
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Lines)
            .WithSummary("إضافة خط إنتاج")
            .WithDescription("الرمز فريد (409 Line.CodeTaken). المحطات بتنضاف للخط من تعديل المحطة (lineId).");
}
