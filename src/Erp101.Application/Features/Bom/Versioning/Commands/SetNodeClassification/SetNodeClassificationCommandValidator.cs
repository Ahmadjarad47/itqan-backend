using Erp101.Domain.Bom;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Versioning.Commands.SetNodeClassification;

internal sealed class SetNodeClassificationCommandValidator : AbstractValidator<SetNodeClassificationCommand>
{
    public SetNodeClassificationCommandValidator()
    {
        RuleFor(c => c.Variability).IsInEnum();
        RuleFor(c => c.InfluenceRole).IsInEnum();
        RuleForEach(c => c.Criteria).IsInEnum();
        RuleFor(c => c.Note).MaximumLength(BomNode.NoteMaxLength).WithMessage($"الملاحظة أطول من {BomNode.NoteMaxLength} حرفاً.");
    }
}
