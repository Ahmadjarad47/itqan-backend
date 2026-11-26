using Erp101.Application.Features.Procurement.Suppliers.Common;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Suppliers.Commands.CreateSupplier;

internal sealed class CreateSupplierCommandValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierCommandValidator()
    {
        RuleFor(c => c.Name).SupplierName();
        RuleFor(c => c.Category).SupplierCategory();
        RuleFor(c => c.Rating).SupplierRating();
        RuleFor(c => c.ContactPerson).ContactPerson();
        RuleFor(c => c.Phone).SupplierPhone();
        RuleFor(c => c.Email).SupplierEmail();
        RuleFor(c => c.City).City();
    }
}
