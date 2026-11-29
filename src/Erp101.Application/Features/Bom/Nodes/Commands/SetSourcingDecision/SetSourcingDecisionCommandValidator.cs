using Erp101.Application.Common.Validation;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetSourcingDecision;

internal sealed class SetSourcingDecisionCommandValidator : AbstractValidator<SetSourcingDecisionCommand>
{
    public SetSourcingDecisionCommandValidator()
    {
        RuleFor(c => c.Decision).IsInEnum();
        RuleFor(c => c.PurchaseUnitPrice).GreaterThanOrEqualTo(0).WithMessage("سعر وحدة الشراء لا يمكن أن يكون سالباً.").WithinPrice(); // B8
    }
}
