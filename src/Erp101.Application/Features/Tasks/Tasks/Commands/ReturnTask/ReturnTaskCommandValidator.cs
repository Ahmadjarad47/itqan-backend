using Erp101.Domain.Tasks;
using FluentValidation;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.ReturnTask;

internal sealed class ReturnTaskCommandValidator : AbstractValidator<ReturnTaskCommand>
{
    public ReturnTaskCommandValidator()
    {
        RuleFor(c => c.Reason).IsInEnum();
        RuleFor(c => c.Note).MaximumLength(WorkTask.NotesMaxLength);
        RuleFor(c => c.Note).NotEmpty().When(c => c.Reason == TaskRejectReason.Other).WithMessage("اكتب ملاحظة عند اختيار «سبب آخر».");
    }
}
