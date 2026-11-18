using Erp101.Application.Features.Inventory.Stock.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordTransfer;

internal sealed class RecordTransferCommandValidator : AbstractValidator<RecordTransferCommand>
{
    public RecordTransferCommandValidator()
    {
        RuleFor(c => c.FromWarehouseId).NotEmpty();
        RuleFor(c => c.ToWarehouseId).NotEmpty();
        RuleFor(c => c.Quantity).Quantity();
        RuleFor(c => c.Date).NotEmpty();
        RuleFor(c => c.Reference).Reference();
    }
}
