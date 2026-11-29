using Erp101.Domain.Inventory;
using Erp101.Application.Common.Validation;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.IssueRequisition;

internal sealed class IssueRequisitionCommandValidator : AbstractValidator<IssueRequisitionCommand>
{
    public IssueRequisitionCommandValidator()
    {
        RuleFor(c => c.Date).NotEmpty();
        RuleFor(c => c.Lines).NotNull()
            .Must(lines => lines.Count <= Requisition.MaxLines).WithMessage($"لا يتجاوز الصرف {Requisition.MaxLines} سطر.")
            .Must(lines => lines.Select(l => l.LineId).Distinct().Count() == lines.Count)
            .WithMessage("كل سطر يُذكر مرة واحدة.");
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.LineId).NotEmpty();
            line.RuleFor(l => l.WarehouseId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThanOrEqualTo(0).WithMessage("كمية الصرف لا يمكن أن تكون سالبة.").WithinQuantity();
            line.RuleFor(l => l.SellPrice).GreaterThanOrEqualTo(0).WithMessage("السعر لا يمكن أن يكون سالباً.").WithinPrice();
        });
    }
}
