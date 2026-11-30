using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardEta;

internal sealed class SetAwardEtaCommandValidator : AbstractValidator<SetAwardEtaCommand>
{
    public SetAwardEtaCommandValidator()
    {
        RuleFor(c => c.Eta).NotEmpty().WithMessage("حدد تاريخ التسليم المقدر.");
        RuleFor(c => c.Reason).MaximumLength(EtaRevision.ReasonMaxLength);
    }
}
