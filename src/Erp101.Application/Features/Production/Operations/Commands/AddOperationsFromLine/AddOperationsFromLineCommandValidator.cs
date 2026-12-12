using FluentValidation;

namespace Erp101.Application.Features.Production.Operations.Commands.AddOperationsFromLine;

internal sealed class AddOperationsFromLineCommandValidator : AbstractValidator<AddOperationsFromLineCommand>
{
    public AddOperationsFromLineCommandValidator()
    {
        RuleFor(c => c.LineId).NotEmpty();
        RuleFor(c => c.Stations).NotNull();
        RuleForEach(c => c.Stations).ChildRules(pick => pick.RuleFor(p => p.WorkstationId).NotEmpty());
        RuleFor(c => c.Stations)
            .Must(picks => picks.Select(p => p.WorkstationId).Distinct().Count() == picks.Count)
            .When(c => c.Stations is not null)
            .WithMessage("المحطة مكررة في الاختيار.");
    }
}
