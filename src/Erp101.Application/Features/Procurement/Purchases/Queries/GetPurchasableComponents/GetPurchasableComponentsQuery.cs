using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasableComponents;

/// <summary>The components of a project decided buy, with the request each already has (spec 11, T1–T3).</summary>
public sealed record GetPurchasableComponentsQuery(Guid ProjectId) : IQuery<IReadOnlyList<PurchasableComponent>>;
