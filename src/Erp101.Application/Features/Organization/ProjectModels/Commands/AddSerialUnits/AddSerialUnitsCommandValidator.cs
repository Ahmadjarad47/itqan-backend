using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.AddSerialUnits;

internal sealed class AddSerialUnitsCommandValidator : AbstractValidator<AddSerialUnitsCommand>
{
    public AddSerialUnitsCommandValidator() =>
        RuleFor(c => c.Count).InclusiveBetween(1, ProjectModel.MaxUnitsPerBatch);
}
