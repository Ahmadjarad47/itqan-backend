using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.ResolveConfiguration;

internal sealed class ResolveConfigurationQueryValidator : AbstractValidator<ResolveConfigurationQuery>
{
    public ResolveConfigurationQueryValidator()
    {
        RuleFor(q => q.Quantity).InclusiveBetween(1, ProductionOrder.MaxQuantity).WithMessage($"الكمية من 1 إلى {ProductionOrder.MaxQuantity}.");
        RuleFor(q => q.Selections).Must(s => s.Select(x => x.NodeId).Distinct().Count() == s.Count).WithMessage("مكوّن مذكور أكثر من مرة بالاختيار.");
    }
}
