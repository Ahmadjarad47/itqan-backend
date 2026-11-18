using Erp101.Application.Features.Inventory.Stock.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordAdjustment;

internal sealed class RecordAdjustmentCommandValidator : AbstractValidator<RecordAdjustmentCommand>
{
    public RecordAdjustmentCommandValidator()
    {
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.CountedQuantity).GreaterThanOrEqualTo(0).WithMessage("الكمية المعدودة لا يمكن أن تكون سالبة.");
        RuleFor(c => c.Date).NotEmpty();
        RuleFor(c => c.Reference).NotEmpty().Reference();
    }
}
