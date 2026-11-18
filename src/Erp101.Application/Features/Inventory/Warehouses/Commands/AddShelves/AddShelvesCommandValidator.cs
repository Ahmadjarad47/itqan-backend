using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Warehouses.Commands.AddShelves;

internal sealed class AddShelvesCommandValidator : AbstractValidator<AddShelvesCommand>
{
    public AddShelvesCommandValidator()
    {
        RuleFor(c => c)
            .Must(c => string.IsNullOrWhiteSpace(c.Code) != string.IsNullOrWhiteSpace(c.Prefix))
            .WithName("code")
            .WithMessage("أرسل رمز رف واحد (code)، أو بادئة وعدداً (prefix وcount) لإضافة مجموعة رفوف.");
        RuleFor(c => c.Code).ShelfCode();
        RuleFor(c => c.Name).ShelfName();
        RuleFor(c => c.Prefix).MaximumLength(Shelf.CodeMaxLength - 3);
        RuleFor(c => c.Count)
            .NotNull()
            .InclusiveBetween(1, Warehouse.MaxShelvesPerBatch)
            .When(c => !string.IsNullOrWhiteSpace(c.Prefix));
    }
}
