using Erp101.Domain.Tasks;
using FluentValidation;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.CreateTask;

internal sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.PurchaseStage).IsInEnum().When(c => c.PurchaseStage is not null);
        RuleFor(c => c.Title).NotNull().MaximumLength(WorkTask.TitleMaxLength);
        RuleFor(c => c.Title).NotEmpty().When(c => c.Kind == WorkTaskKind.Custom).WithMessage("أدخل عنوان المهمة.");
        RuleFor(c => c.Description).NotNull().MaximumLength(WorkTask.TextMaxLength);
        RuleFor(c => c.Notes).NotNull().MaximumLength(WorkTask.NotesMaxLength);
        RuleFor(c => c.DepartmentId).NotEmpty();
        RuleFor(c => c.AssigneeId).NotEmpty();
        RuleFor(c => c.EndDate).GreaterThanOrEqualTo(c => c.StartDate).WithMessage("تاريخ النهاية قبل تاريخ البداية.");
        RuleFor(c => c.TargetQuantity).GreaterThan(0).When(c => c.TargetQuantity is not null).WithMessage("الكمية المستهدفة يجب أن تكون أكبر من صفر.");
        RuleFor(c => c.TargetQuantity).LessThanOrEqualTo(99_999_999m);
    }
}
