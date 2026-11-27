using Erp101.Application.Features.CustomFields.Definitions.Common;
using FluentValidation;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.CreateFieldDefinition;

internal sealed class CreateFieldDefinitionCommandValidator : AbstractValidator<CreateFieldDefinitionCommand>
{
    public CreateFieldDefinitionCommandValidator()
    {
        RuleFor(c => c.Entity).IsInEnum();
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Label).FieldLabel();
        RuleFor(c => c.Options).FieldOptions();
        RuleFor(c => c.Placeholder).FieldPlaceholder();
        RuleFor(c => c.Unit).FieldUnit();
    }
}
