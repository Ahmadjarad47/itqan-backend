using Erp101.Application.Features.Organization.Projects.Common;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Projects.Commands.UpdateProject;

internal sealed class UpdateProjectCommandValidator : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectCommandValidator()
    {
        RuleFor(c => c.Name).ProjectName();
        RuleFor(c => c.Customer).ProjectCustomer();
        RuleFor(c => c.ProductionQuantity).ProductionQuantity();
        RuleFor(c => c.DueDate).NotEmpty();
        RuleFor(c => c.Status).IsInEnum();
    }
}
