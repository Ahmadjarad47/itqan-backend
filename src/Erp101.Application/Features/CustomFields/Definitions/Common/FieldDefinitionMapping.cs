using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Definitions.Common;

internal static class FieldDefinitionMapping
{
    public static FieldDefinitionResponse ToResponse(this FieldDefinition f) => new(
        f.Id, f.Entity, f.Label, f.Type, f.Required, f.Options, f.Placeholder, f.Unit, f.Position, f.Active, f.ShowInList, f.CreatedAt, f.Version);
}
