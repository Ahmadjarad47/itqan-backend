using Erp101.Domain.Tasks;
using FluentValidation;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.LogTaskProgress;

internal sealed class LogTaskProgressCommandValidator : AbstractValidator<LogTaskProgressCommand>
{
    public LogTaskProgressCommandValidator()
    {
        RuleFor(c => c.CompletedQuantity).GreaterThanOrEqualTo(0).WithMessage("الكمية المنجزة لا يمكن أن تكون سالبة.").LessThanOrEqualTo(99_999_999m);
        RuleFor(c => c.Note).MaximumLength(TaskProgressEntry.NoteMaxLength);
    }
}
