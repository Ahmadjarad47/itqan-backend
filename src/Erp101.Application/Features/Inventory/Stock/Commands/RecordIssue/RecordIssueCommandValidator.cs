using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordIssue;

internal sealed class RecordIssueCommandValidator : AbstractValidator<RecordIssueCommand>
{
    public RecordIssueCommandValidator()
    {
        RuleFor(c => c.Type)
            .Must(t => t is StockMovementType.Issue or StockMovementType.Writeoff)
            .WithMessage("نوع الصرف: issue (صرف) أو writeoff (إتلاف).");
        RuleFor(c => c.ShelfId).Null().When(c => c.WarehouseId is null).WithMessage("حدّد المستودع مع الرف.");
        RuleFor(c => c.Quantity).Quantity();
        RuleFor(c => c.SellPrice).Price();
        RuleFor(c => c.Date).NotEmpty();
        RuleFor(c => c.DocumentNo).DocumentNo();
        RuleFor(c => c.Reference).NotEmpty().Reference();
    }
}
