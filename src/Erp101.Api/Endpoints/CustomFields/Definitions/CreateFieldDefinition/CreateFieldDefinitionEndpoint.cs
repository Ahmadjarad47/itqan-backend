using Erp101.Api.Infrastructure;
using Erp101.Application.Features.CustomFields.Definitions.Commands.CreateFieldDefinition;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.CreateFieldDefinition;

internal sealed class CreateFieldDefinitionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("custom-fields", async (CreateFieldDefinitionRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var command = new CreateFieldDefinitionCommand(
                    r.Entity, r.Type, r.Label ?? string.Empty, r.Required, r.Options ?? [], r.Placeholder ?? string.Empty, r.Unit ?? string.Empty, r.Active, r.ShowInList);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, d => d.Version, d => $"/api/v1/custom-fields/{d.Id}");
            })
            .RequireAuthorization(Permissions.AdminFields)
            .WithTags(CustomFieldsTags.Definitions)
            .WithSummary("Define a field")
            .WithDescription("entity: bom-node | supplier | purchase | material | operation. type: text | textarea | number | date | select | multiselect | checkbox | url. "
                + "Label unique per entity (409 CustomField.LabelTaken). select and multiselect need 1 to 50 options, every other type none (400 CustomField.InvalidOptions). "
                + "The field goes last. The entity and the type can never change afterwards.");
}
