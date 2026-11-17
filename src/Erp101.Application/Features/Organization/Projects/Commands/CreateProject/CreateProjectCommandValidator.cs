using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProject;

internal sealed class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(Project.CodeMaxLength);
        RuleFor(c => c.Name).ProjectName();
        RuleFor(c => c.Customer).ProjectCustomer();
        RuleFor(c => c.ProductionQuantity).ProductionQuantity();
        RuleFor(c => c.DueDate).NotEmpty();
        RuleFor(c => c.Discipline).IsInEnum();
        RuleFor(c => c.Description).NotNull().MaximumLength(BomNode.DescriptionMaxLength);
    }
}
