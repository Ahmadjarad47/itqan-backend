using Erp101.Application.Features.Organization.Programs.Common;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Programs.Commands.UpdateProgram;

internal sealed class UpdateProgramCommandValidator : AbstractValidator<UpdateProgramCommand>
{
    public UpdateProgramCommandValidator()
    {
        RuleFor(c => c.Code).ProgramCode();
        RuleFor(c => c.Name).ProgramName();
        RuleFor(c => c.Description).ProgramDescription();
    }
}
