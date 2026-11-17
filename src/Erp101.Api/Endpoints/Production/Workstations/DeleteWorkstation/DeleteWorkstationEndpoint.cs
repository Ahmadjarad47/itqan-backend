using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Workstations.Commands.DeleteWorkstation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Workstations.DeleteWorkstation;

internal sealed class DeleteWorkstationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("workstations/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteWorkstationCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Workstations)
            .WithSummary("حذف محطة عمل (If-Match)")
            .WithDescription("المحطة المستعملة بعمليات ما بتنحذف (409 Workstation.InUse مع العدد).");
}
