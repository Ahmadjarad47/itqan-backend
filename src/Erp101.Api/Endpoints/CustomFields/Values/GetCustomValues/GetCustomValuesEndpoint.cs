using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Values.Queries.GetCustomValues;
using Erp101.Domain.CustomFields;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Values.GetCustomValues;

internal sealed class GetCustomValuesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("custom-fields/values/{entity}/{id:guid}", async (string entity, Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                if (KebabCaseEnum.ParseQuery<CustomFieldEntity>(entity, nameof(entity), out var problem) is not { } kind)
                {
                    return problem ?? Results.BadRequest();
                }

                return (await sender.Send(new GetCustomValuesQuery(kind, id), ct)).ToETagResult(response, v => v.Version);
            })
            .WithTags(CustomFieldsTags.Values)
            .WithSummary("A record's custom values (returns the record's ETag)")
            .WithDescription("entity: bom-node | supplier | purchase | material | operation. Needs that record's view permission (component projects.view, supplier and purchase procurement.view, "
                + "card inventory.view, operation production.view; 403 CustomField.Forbidden). missing lists the active required fields with no value.");
}
