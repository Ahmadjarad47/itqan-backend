using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Definitions.Commands.ReorderFieldDefinitions;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.ReorderFieldDefinitions;

internal sealed class ReorderFieldDefinitionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("custom-fields/order", async (ReorderFieldDefinitionsRequest r, ISender sender, CancellationToken ct) =>
                (await sender.Send(new ReorderFieldDefinitionsCommand(r.Entity, r.Ids ?? []), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.AdminFields)
            .WithTags(CustomFieldsTags.Definitions)
            .WithSummary("Reorder an entity's fields")
            .WithDescription("{ entity, ids }: every definition of the entity exactly once, in the new order (400 CustomField.InvalidOrder otherwise). Returns the list in order.");
}
