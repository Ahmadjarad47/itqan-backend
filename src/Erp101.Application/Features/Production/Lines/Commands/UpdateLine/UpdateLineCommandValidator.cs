using Erp101.Application.Features.Production.Lines.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Lines.Commands.UpdateLine;

internal sealed class UpdateLineCommandValidator : AbstractValidator<UpdateLineCommand>
{
    public UpdateLineCommandValidator()
    {
        RuleFor(c => c.Code).LineCode();
        RuleFor(c => c.Name).LineName();
    }
}
