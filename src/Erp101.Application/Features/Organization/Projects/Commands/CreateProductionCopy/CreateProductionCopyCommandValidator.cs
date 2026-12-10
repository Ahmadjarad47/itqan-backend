using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProductionCopy;

internal sealed class CreateProductionCopyCommandValidator : AbstractValidator<CreateProductionCopyCommand>
{
    public CreateProductionCopyCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(Project.CodeMaxLength);
        RuleFor(c => c.Name).ProjectName();
        RuleFor(c => c.ProductionQuantity).ProductionQuantity();
        RuleFor(c => c.DueDate).NotEmpty();
    }
}
