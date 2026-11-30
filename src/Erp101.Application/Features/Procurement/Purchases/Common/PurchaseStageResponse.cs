using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

public sealed record PurchaseStageResponse(
    PurchaseStageKey Key,
    int Position,
    string Label,
    bool Done,
    DateOnly? Date,
    DateOnly? StartDate,
    string Note,
    bool Skipped);
