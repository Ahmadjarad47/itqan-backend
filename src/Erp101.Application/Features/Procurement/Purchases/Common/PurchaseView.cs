using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

internal static class PurchaseView
{
    /// <summary>The response with supplier names and the component and project codes, and every computed value as of <paramref name="today"/>.</summary>
    public static async Task<PurchaseResponse> BuildAsync(IApplicationDbContext db, PurchaseRequest p, DateOnly today, CancellationToken cancellationToken) =>
        (await BuildManyAsync(db, [p], today, cancellationToken))[0];

    /// <summary>The same response for several requests; the supplier names, component codes and project codes are each read in one query.</summary>
    public static async Task<IReadOnlyList<PurchaseResponse>> BuildManyAsync(
        IApplicationDbContext db, IReadOnlyCollection<PurchaseRequest> requests, DateOnly today, CancellationToken cancellationToken)
    {
        var supplierIds = requests
            .SelectMany(p => p.Contacts.Select(c => c.SupplierId).Concat(p.Quotes.Select(q => q.SupplierId)).Concat(p.SupplierId is { } s ? new[] { s } : []))
            .Distinct().ToList();
        var nodeIds = requests.Where(p => p.NodeId != null).Select(p => p.NodeId!.Value).Distinct().ToList();
        var projectIds = requests.Where(p => p.ProjectId != null).Select(p => p.ProjectId!.Value).Distinct().ToList();

        var suppliers = await db.Suppliers.AsNoTracking().Where(x => supplierIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        var nodeCodes = await db.BomNodes.AsNoTracking().Where(n => nodeIds.Contains(n.Id)).ToDictionaryAsync(n => n.Id, n => n.Code, cancellationToken);
        var projectCodes = await db.Projects.AsNoTracking().Where(x => projectIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code, cancellationToken);

        return
        [
            .. requests.Select(p => Build(
                p, today, suppliers, p.NodeId is { } nodeId ? nodeCodes.GetValueOrDefault(nodeId) : null, p.ProjectId is { } projectId ? projectCodes.GetValueOrDefault(projectId) : null)),
        ];
    }

    private static PurchaseResponse Build(PurchaseRequest p, DateOnly today, IReadOnlyDictionary<Guid, string> suppliers, string? nodeCode, string? projectCode)
    {
        string Name(Guid id) => suppliers.GetValueOrDefault(id, string.Empty);

        var quotes = p.Quotes.OrderBy(q => q.Id).ToList();
        var results = p.Mcdm.Evaluate(quotes.Select(q => q.Id));
        var current = p.CurrentStageIndex;
        return new PurchaseResponse(
            p.Id, p.Number, p.Title, p.Kind, p.ProjectId, projectCode, p.NodeId, nodeCode, p.MaterialId, p.WarehouseId, p.Quantity, p.Unit, p.Priority,
            p.SupplierId, p.SupplierId is { } sid ? Name(sid) : null, p.ChosenQuoteId, p.UnitPrice, p.Eta, p.RevisedEta, p.QualityResult, p.CorrectiveAction,
            current >= PurchaseRequest.StageCount ? null : (PurchaseStageKey)current,
            p.Stages.Count(x => x.Done), p.Progress, PurchaseLabels.Status(p), p.IsCompleted, p.ResearchDays(today), p.EtaDelayDays(today), p.IsDelayedOn(today),
            p.Contacts.Count(c => c.IsOverdueOn(today)),
            [.. p.Stages.OrderBy(x => x.Position).Select(x => new PurchaseStageResponse(x.Key, x.Position, PurchaseLabels.Stage(x.Key), x.Done, x.Date, x.StartDate, x.Note))],
            [.. p.Contacts.OrderBy(c => c.Id).Select(c => new PurchaseContactResponse(
                c.Id, c.SupplierId, Name(c.SupplierId), c.ContactedAt, c.Channel, c.ExpectedReplyDate, c.Note, c.Replied, c.IsOverdueOn(today)))],
            [.. quotes.Select(q => new PurchaseQuoteResponse(
                q.Id, q.SupplierId, Name(q.SupplierId), q.UnitPrice, q.LeadTimeDays, q.ShippingCost, q.PaymentTerms, q.Warranty, q.ValidUntil, q.ReceivedAt,
                q.Channel, q.Note, q.TotalFor(p.Quantity), q.Id == p.ChosenQuoteId))],
            new PurchaseMcdmResponse(p.Mcdm.Criteria, p.Mcdm.Scores, results),
            p.CreatedAt, p.Version, p.CustomFields);
    }
}
