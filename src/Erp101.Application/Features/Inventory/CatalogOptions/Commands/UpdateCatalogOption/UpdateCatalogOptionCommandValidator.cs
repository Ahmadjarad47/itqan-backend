using Erp101.Application.Features.Inventory.CatalogOptions.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.UpdateCatalogOption;

internal sealed class UpdateCatalogOptionCommandValidator : AbstractValidator<UpdateCatalogOptionCommand>
{
    public UpdateCatalogOptionCommandValidator()
    {
        RuleFor(c => c.Name).OptionName();
        RuleFor(c => c.Code).OptionCode();
    }
}
