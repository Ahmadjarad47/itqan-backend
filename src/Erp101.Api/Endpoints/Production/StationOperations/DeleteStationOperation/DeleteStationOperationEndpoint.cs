using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.StationOperations.Commands.DeleteStationOperation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.StationOperations.DeleteStationOperation;

internal sealed class DeleteStationOperationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("station-operations/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteStationOperationCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.StationOperations)
            .WithSummary("حذف عملية محطة (If-Match)")
            .WithDescription("المسارات محتفظة بنسختها، فالحذف ما بيأثر عليها.");
}
