using FluentValidation;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetSourcingDecision;

internal sealed class SetSourcingDecisionCommandValidator : AbstractValidator<SetSourcingDecisionCommand>
{
    public SetSourcingDecisionCommandValidator()
    {
        RuleFor(c => c.Decision).IsInEnum();
    }
}
