using Erp101.Domain.Tasks;
using FluentValidation;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.ResendTask;

internal sealed class ResendTaskCommandValidator : AbstractValidator<ResendTaskCommand>
{
    public ResendTaskCommandValidator()
    {
        RuleFor(c => c.DepartmentId).NotEmpty();
        RuleFor(c => c.AssigneeId).NotEmpty();
        RuleFor(c => c.Note).MaximumLength(TaskEvent.NoteMaxLength);
    }
}
