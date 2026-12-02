using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Lines.Commands.DeleteLine;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Lines.DeleteLine;

internal sealed class DeleteLineEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("production/lines/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteLineCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Lines)
            .WithSummary("حذف خط إنتاج (If-Match)")
            .WithDescription("الخط اللي فيه محطات ما بينحذف (409 Line.InUse مع العدد).");
}
