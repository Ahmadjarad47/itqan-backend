using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasableComponents;

/// <summary><paramref name="LotSize"/> is the quantity a request would ask for; <paramref name="RequestId"/> is set when the component has one.</summary>
public sealed record PurchasableComponent(
    Guid NodeId,
    string Code,
    string Name,
    string ProductName,
    decimal LotSize,
    UnitOfMeasure Unit,
    int SpecificationFiles,
    Guid? RequestId);
