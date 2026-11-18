using Erp101.Application.Features.Inventory.Warehouses.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateWarehouse;

internal sealed class UpdateWarehouseCommandValidator : AbstractValidator<UpdateWarehouseCommand>
{
    public UpdateWarehouseCommandValidator()
    {
        RuleFor(c => c.Code).WarehouseCode();
        RuleFor(c => c.Name).WarehouseName();
        RuleFor(c => c.Address).Address();
        RuleFor(c => c.Phones).Phones();
    }
}
