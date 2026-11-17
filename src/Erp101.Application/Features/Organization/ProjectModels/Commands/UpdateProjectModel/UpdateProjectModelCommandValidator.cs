using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateProjectModel;

internal sealed class UpdateProjectModelCommandValidator : AbstractValidator<UpdateProjectModelCommand>
{
    public UpdateProjectModelCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(ProjectModel.CodeMaxLength);
        RuleFor(c => c.Name).ModelName();
        RuleFor(c => c.Description).ModelDescription();
    }
}
