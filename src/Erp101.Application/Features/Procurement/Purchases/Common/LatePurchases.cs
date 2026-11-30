using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>Shared by the purchase list and the supply screen, so both call the same requests late.</summary>
internal static class LatePurchases
{
    /// <summary>
    /// Not received yet and past the ETA: the delay is measured to the delivery date once the goods arrived, and to today
    /// until then.
    /// </summary>
    public static IQueryable<PurchaseRequest> Late(this IQueryable<PurchaseRequest> requests, DateOnly today) => requests.Where(p =>
        (p.RevisedEta ?? p.Eta) != null
        && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)
        && (p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done && s.Date != null)
            ? p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done && s.Date > (p.RevisedEta ?? p.Eta))
            : (p.RevisedEta ?? p.Eta) < today));
}
