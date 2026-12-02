using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.OperationGroups.Commands.UpdateOperationGroup;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.OperationGroups.UpdateOperationGroup;

internal sealed class UpdateOperationGroupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("operation-groups/{id:guid}", async (Guid id, UpdateOperationGroupRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateOperationGroupCommand(id, r.UnitCost, version), ct)).ToETagResult(http.Response, g => g.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("تعديل تكلفة المجموعة (If-Match)");
}
