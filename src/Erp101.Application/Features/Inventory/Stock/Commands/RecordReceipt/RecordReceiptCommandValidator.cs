using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Inventory;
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
        // Opening comes only from creating a card, and supply only from receiving a purchase.
        RuleFor(c => c.Source)
            .Must(source => source is ReceiptSource.Invoice or ReceiptSource.Return or ReceiptSource.Other)
            .WithMessage("مصدر الاستلام اليدوي: فاتورة أو مرتجع أو أخرى.");
        RuleFor(c => c.DocumentNo).DocumentNo();
        RuleFor(c => c.Reference).Reference();
    }
}
