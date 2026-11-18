using Erp101.Application.Features.Inventory.CatalogOptions.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.CreateCatalogOption;

internal sealed class CreateCatalogOptionCommandValidator : AbstractValidator<CreateCatalogOptionCommand>
{
    public CreateCatalogOptionCommandValidator()
    {
        RuleFor(c => c.List).IsInEnum();
        RuleFor(c => c.Name).OptionName();
        RuleFor(c => c.Code).OptionCode();
    }
}
