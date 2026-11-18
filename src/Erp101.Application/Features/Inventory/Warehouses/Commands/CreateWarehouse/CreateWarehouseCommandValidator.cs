using Erp101.Application.Features.Inventory.Warehouses.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.CreateWarehouse;

internal sealed class CreateWarehouseCommandValidator : AbstractValidator<CreateWarehouseCommand>
{
    public CreateWarehouseCommandValidator()
    {
        RuleFor(c => c.Code).WarehouseCode();
        RuleFor(c => c.Name).WarehouseName();
        RuleFor(c => c.Address).Address();
        RuleFor(c => c.Phones).Phones();
    }
}
