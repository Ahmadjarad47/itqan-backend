using Erp101.Application.Features.Production.Lines.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Lines.Commands.CreateLine;

internal sealed class CreateLineCommandValidator : AbstractValidator<CreateLineCommand>
{
    public CreateLineCommandValidator()
    {
        RuleFor(c => c.Code).LineCode();
        RuleFor(c => c.Name).LineName();
    }
}
