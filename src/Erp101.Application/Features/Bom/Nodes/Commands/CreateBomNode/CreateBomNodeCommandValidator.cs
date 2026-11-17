using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Nodes.Commands.CreateBomNode;

internal sealed class CreateBomNodeCommandValidator : AbstractValidator<CreateBomNodeCommand>
{
    public CreateBomNodeCommandValidator()
    {
        RuleFor(c => c.Code).MaximumLength(BomNode.CodeMaxLength);
        RuleFor(c => c.Name).NodeName();
        RuleFor(c => c.Description).NodeDescription();
        RuleFor(c => c.Discipline).IsInEnum();
        RuleFor(c => c.Quantity).NodeQuantity();
        RuleFor(c => c.Unit).IsInEnum();
    }
}
