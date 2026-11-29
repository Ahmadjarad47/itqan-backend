using Erp101.Application.Common.Validation;
using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Requisitions.Common;

/// <summary>Q2 field rules shared by the create and update validators.</summary>
internal static class RequisitionRules
{
    public static void RequisitionLines<T>(this IRuleBuilderInitial<T, IReadOnlyList<RequisitionLineInput>> rule) =>
        rule.NotEmpty().WithMessage("أضف عنصراً واحداً على الأقل مع الكمية.")
            .Must(lines => lines is null || lines.Count <= Requisition.MaxLines)
            .WithMessage($"لا يتجاوز الطلب {Requisition.MaxLines} سطر.");

    public static void ValidLine<T>(this IRuleBuilderInitialCollection<T, RequisitionLineInput> rule) =>
        rule.ChildRules(line =>
        {
            line.RuleFor(l => l.MaterialId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0).WithMessage("الكمية المطلوبة يجب أن تكون أكبر من صفر.").WithinQuantity();
            line.RuleFor(l => l.Note).MaximumLength(RequisitionLine.NoteMaxLength);
        });

    public static IRuleBuilderOptions<T, string> Requester<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Requisition.RequesterMaxLength);

    public static IRuleBuilderOptions<T, string> Notes<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Requisition.NotesMaxLength);
}
