using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseMcdm;

/// <summary>Only that the matrix is there; its rules (weights, score range, known quotes and criteria) are the domain's (R8).</summary>
internal sealed class SetPurchaseMcdmCommandValidator : AbstractValidator<SetPurchaseMcdmCommand>
{
    public SetPurchaseMcdmCommandValidator()
    {
        RuleFor(c => c.Criteria).NotNull().NotEmpty().WithMessage("أضف معياراً واحداً على الأقل.");
        RuleFor(c => c.Scores).NotNull();
    }
}
