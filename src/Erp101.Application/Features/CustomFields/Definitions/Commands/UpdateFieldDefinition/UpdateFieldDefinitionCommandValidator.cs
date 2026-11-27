using Erp101.Application.Features.CustomFields.Definitions.Common;
using FluentValidation;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.UpdateFieldDefinition;

internal sealed class UpdateFieldDefinitionCommandValidator : AbstractValidator<UpdateFieldDefinitionCommand>
{
    public UpdateFieldDefinitionCommandValidator()
    {
        RuleFor(c => c.Label).FieldLabel();
        RuleFor(c => c.Options).FieldOptions();
        RuleFor(c => c.Placeholder).FieldPlaceholder();
        RuleFor(c => c.Unit).FieldUnit();
    }
}
