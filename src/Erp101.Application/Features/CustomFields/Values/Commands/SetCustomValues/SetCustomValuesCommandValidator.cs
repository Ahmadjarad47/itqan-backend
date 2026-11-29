using FluentValidation;

namespace Erp101.Application.Features.CustomFields.Values.Commands.SetCustomValues;

internal sealed class SetCustomValuesCommandValidator : AbstractValidator<SetCustomValuesCommand>
{
    private const int MaxValues = 100;
    private const int MaxKeyLength = 64;

    public SetCustomValuesCommandValidator()
    {
        RuleFor(c => c.Entity).IsInEnum();
        RuleFor(c => c.Values).NotNull()
            .Must(values => values.Count <= MaxValues).WithMessage($"عدد الحقول في الطلب لا يتجاوز {MaxValues}.")
            .Must(values => values.Keys.All(key => key.Length <= MaxKeyLength)).WithMessage("رمز حقل غير صالح.");
    }
}
