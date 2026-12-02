using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.CreateProductionOrder;

internal sealed class CreateProductionOrderCommandValidator : AbstractValidator<CreateProductionOrderCommand>
{
    public CreateProductionOrderCommandValidator()
    {
        RuleFor(c => c.Quantity).InclusiveBetween(1, ProductionOrder.MaxQuantity).WithMessage($"الكمية من 1 إلى {ProductionOrder.MaxQuantity}.");
        RuleFor(c => c.ContractRef).NotEmpty().WithMessage("رقم أو مرجع العقد مطلوب.")
            .MaximumLength(ProductionOrder.ContractRefMaxLength).WithMessage($"مرجع العقد أطول من {ProductionOrder.ContractRefMaxLength} حرفاً.");
        RuleFor(c => c.ModelName).MaximumLength(ProjectModel.NameMaxLength).WithMessage($"اسم الموديل أطول من {ProjectModel.NameMaxLength} حرفاً.");
        RuleFor(c => c.Selections).Must(s => s.Select(x => x.NodeId).Distinct().Count() == s.Count).WithMessage("مكوّن مذكور أكثر من مرة بالاختيار.");
    }
}
