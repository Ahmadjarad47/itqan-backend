using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.OperationGroups.Commands.DeleteOperationGroup;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.OperationGroups.DeleteOperationGroup;

internal sealed class DeleteOperationGroupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("operation-groups/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteOperationGroupCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("فك مجموعة عمليات (If-Match)")
            .WithDescription("كل عملية بترجع بتكلفتها لحالها.");
}
