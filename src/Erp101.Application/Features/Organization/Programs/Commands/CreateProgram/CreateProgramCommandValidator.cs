using Erp101.Application.Features.Organization.Programs.Common;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Programs.Commands.CreateProgram;

internal sealed class CreateProgramCommandValidator : AbstractValidator<CreateProgramCommand>
{
    public CreateProgramCommandValidator()
    {
        RuleFor(c => c.Code).ProgramCode();
        RuleFor(c => c.Name).ProgramName();
        RuleFor(c => c.Description).ProgramDescription();
    }
}
