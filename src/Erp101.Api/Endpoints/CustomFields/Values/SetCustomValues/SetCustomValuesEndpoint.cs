using System.Text.Json;
using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Values.Commands.SetCustomValues;
using Erp101.Domain.CustomFields;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Values.SetCustomValues;

internal sealed class SetCustomValuesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("custom-fields/values/{entity}/{id:guid}", async (string entity, Guid id, SetCustomValuesRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                if (KebabCaseEnum.ParseQuery<CustomFieldEntity>(entity, nameof(entity), out var entityProblem) is not { } kind)
                {
                    return entityProblem ?? Results.BadRequest();
                }

                var values = r.Values ?? new Dictionary<string, JsonElement>();
                return (await sender.Send(new SetCustomValuesCommand(kind, id, values, version), ct)).ToETagResult(http.Response, v => v.Version);
            })
            // The permission depends on the record, so the handler checks it; the small limit bounds what is parsed before that.
            .WithMetadata(new BodyLimit(64 * 1024))
            .WithTags(CustomFieldsTags.Values)
            .WithSummary("Save a record's custom values (If-Match of the record)")
            .WithDescription("Body { values: { \"<definition id>\": value } }. Needs that record's edit permission (component bom.edit, supplier suppliers.manage, purchase procurement.manage, "
                + "card inventory.manage, operation routing.edit; 403 CustomField.Forbidden). Keys must be active definitions of the entity (400 CustomField.UnknownField). "
                + "Types: text/textarea/url string, number, date yyyy-MM-dd, select one option, multiselect a list of options, checkbox true/false (400 CustomField.InvalidValue). "
                + "null or an empty value clears it, and a field left out is cleared too. Active required fields need a value (400 CustomField.Required). "
                + "Values of deleted or deactivated fields are kept. Returns the values and the record's new ETag.");
}
