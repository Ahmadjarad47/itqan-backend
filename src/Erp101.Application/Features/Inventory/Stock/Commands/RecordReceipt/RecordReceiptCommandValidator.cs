using Erp101.Application.Features.Inventory.Stock.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordReceipt;

internal sealed class RecordReceiptCommandValidator : AbstractValidator<RecordReceiptCommand>
{
    public RecordReceiptCommandValidator()
    {
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.Quantity).Quantity();
        RuleFor(c => c.UnitCost).Price();
        RuleFor(c => c.Date).NotEmpty();
        RuleFor(c => c.Source).IsInEnum();
        RuleFor(c => c.DocumentNo).DocumentNo();
        RuleFor(c => c.Reference).Reference();
    }
}
