using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.OperationGroups.Commands.CreateOperationGroup;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.OperationGroups.CreateOperationGroup;

internal sealed class CreateOperationGroupEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("nodes/{nodeId:guid}/operation-groups", async (
                    Guid nodeId, CreateOperationGroupRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateOperationGroupCommand(nodeId, r.OperationIds ?? [], r.UnitCost), ct))
                    .ToCreatedETagResult(response, g => g.Version, g => $"/api/v1/operation-groups/{g.Id}"))
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("جمع عمليات متتالية عند نفس الجهة")
            .WithDescription("operationIds: عمليتين أو أكتر من مسار المكوّن، متتالية بلا عملية بيناتها، خارج المصنع، ونفس اسم الجهة. "
                + "unitCost تكلفة المجموعة لوحدة وحدة من العنصر وبتحلّ محل تكاليف الأعضاء. "
                + "422 OperationGroup.NotConsecutive / DifferentPlace / TooFew، 409 OperationGroup.AlreadyGrouped.");
}
