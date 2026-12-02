using Erp101.Application.Features.Production.OperationGroups.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.UpdateOperationGroup;

internal sealed class UpdateOperationGroupCommandValidator : AbstractValidator<UpdateOperationGroupCommand>
{
    public UpdateOperationGroupCommandValidator() => RuleFor(c => c.UnitCost).GroupCost();
}
