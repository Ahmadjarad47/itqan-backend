using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.CreateProjectModel;

internal sealed class CreateProjectModelCommandValidator : AbstractValidator<CreateProjectModelCommand>
{
    public CreateProjectModelCommandValidator()
    {
        RuleFor(c => c.Code).MaximumLength(ProjectModel.CodeMaxLength);
        RuleFor(c => c.Name).ModelName();
        RuleFor(c => c.Description).ModelDescription();
    }
}
