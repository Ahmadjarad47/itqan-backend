using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

/// <summary>What each tab holds, used both to filter the table and to count the tabs.</summary>
internal static class SupplySegments
{
    public static IQueryable<PurchaseRequest> In(this IQueryable<PurchaseRequest> requests, SupplySegment segment, DateOnly today) => segment switch
    {
        SupplySegment.Open => requests.Where(p =>
            !p.Stages.Any(s => s.Key == PurchaseStageKey.QualityControl && s.Done)
            && (p.QualityResult == null || p.QualityResult != QualityResult.Failed)),
        SupplySegment.Awaiting => requests.Where(p =>
            p.QualityResult == QualityResult.Passed
            && p.Stages.Any(s => s.Key == PurchaseStageKey.QualityControl && s.Done)
            && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
        // The delay is measured to the delivery date once the goods arrived, and to today until then.
        SupplySegment.Late => requests.Where(p =>
            p.Eta != null
            && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)
            && (p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done && s.Date != null)
                ? p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done && s.Date > p.Eta)
                : p.Eta < today)),
        SupplySegment.Rejected => requests.Where(p => p.QualityResult == QualityResult.Failed),
        SupplySegment.Received => requests.Where(p => p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
        SupplySegment.Pending => requests.Where(p => !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
        _ => requests,
    };
}
