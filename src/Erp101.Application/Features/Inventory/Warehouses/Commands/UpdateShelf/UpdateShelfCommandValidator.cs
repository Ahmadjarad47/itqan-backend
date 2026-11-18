using Erp101.Application.Features.Inventory.Warehouses.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateShelf;

internal sealed class UpdateShelfCommandValidator : AbstractValidator<UpdateShelfCommand>
{
    public UpdateShelfCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().ShelfCode();
        RuleFor(c => c.Name).NotNull().ShelfName();
    }
}
