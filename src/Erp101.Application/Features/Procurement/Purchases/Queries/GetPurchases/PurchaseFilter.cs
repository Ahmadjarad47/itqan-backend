using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;

/// <summary>The filters of the purchase list, shared by the list and by <c>view=full</c>.</summary>
internal static class PurchaseFilter
{
    public static IQueryable<PurchaseRequest> Apply(IQueryable<PurchaseRequest> requests, GetPurchasesQuery query, DateOnly today)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var number = term.ToUpperInvariant(); // numbers are written in capitals
            requests = requests.Where(p => p.Number.Contains(number) || p.Title.Contains(term));
        }

        if (query.Kind is { } kind)
        {
            requests = kind switch
            {
                PurchaseKind.Component => requests.Where(p => p.NodeId != null),
                PurchaseKind.Supply => requests.Where(p => p.NodeId == null && p.MaterialId != null),
                _ => requests.Where(p => p.NodeId == null && p.MaterialId == null),
            };
        }

        if (query.ProjectId is { } projectId)
        {
            requests = requests.Where(p => p.ProjectId == projectId);
        }

        if (query.SupplierId is { } supplierId)
        {
            requests = requests.Where(p => p.Awards.Any(a => a.SupplierId == supplierId));
        }

        if (query.Involving is { } involving)
        {
            requests = requests.Where(p => p.SupplierId == involving || p.Quotes.Any(q => q.SupplierId == involving));
        }

        if (query.NodeId is { } nodeId)
        {
            requests = requests.Where(p => p.NodeId == nodeId);
        }

        if (query.WithoutProject)
        {
            requests = requests.Where(p => p.ProjectId == null);
        }

        if (query.Priority is { } priority)
        {
            requests = requests.Where(p => p.Priority == priority);
        }

        if (query.Stage is { } stage)
        {
            // The first open stage: this one is open and the one before it (if any) is done.
            var position = (int)stage + 1;
            requests = requests.Where(p =>
                p.Stages.Any(s => s.Key == stage && !s.Done) && (position == 1 || p.Stages.Any(s => s.Position == position - 1 && s.Done)));
        }

        if (query.State is { } state)
        {
            requests = requests.InState(state, today);
        }

        return requests;
    }

    /// <summary>What each state holds, used both to filter the list and to count the requests in it.</summary>
    public static IQueryable<PurchaseRequest> InState(this IQueryable<PurchaseRequest> requests, PurchaseState state, DateOnly today) =>
        state switch
        {
            PurchaseState.Open => requests.Where(p => !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
            PurchaseState.Completed => requests.Where(p => p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
            PurchaseState.Incoming => requests.Where(p =>
                p.Stages.Any(s => s.Key == PurchaseStageKey.PoCreated && s.Done) && !p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done)),
            PurchaseState.AwaitingQuotes => requests.Where(p =>
                p.Stages.Any(s => s.Key == PurchaseStageKey.RfqSent && s.Done) && !p.Stages.Any(s => s.Key == PurchaseStageKey.OptionsPresented && s.Done)),
            PurchaseState.AwaitingReceipt => requests.Where(p =>
                p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done) && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
            PurchaseState.Late => requests.Late(today),
            _ => requests.Where(p => (p.RevisedEta ?? p.Eta) < today && !p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done)),
        };
}
