using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Procurement;
using Erp101.Domain.Files;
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
            .SelectMany(p => p.Contacts.Select(c => c.SupplierId).Concat(p.Quotes.Select(q => q.SupplierId)).Concat(p.Awards.Select(a => a.SupplierId)))
            .Distinct().ToList();
        var nodeIds = requests.Where(p => p.NodeId != null).Select(p => p.NodeId!.Value).Distinct().ToList();
        var projectIds = requests.Where(p => p.ProjectId != null).Select(p => p.ProjectId!.Value).Distinct().ToList();

        var suppliers = await db.Suppliers.AsNoTracking().Where(x => supplierIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        var nodes = await db.BomNodes.AsNoTracking().Where(n => nodeIds.Contains(n.Id))
            .Select(n => new { n.Id, n.Code, n.Name }).ToDictionaryAsync(n => n.Id, cancellationToken);
        var projects = await db.Projects.AsNoTracking().Where(x => projectIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Code, x.Name }).ToDictionaryAsync(x => x.Id, cancellationToken);
        var files = (await db.Attachments.AsNoTracking()
                .Where(a => a.OwnerType == AttachmentOwnerType.BomNode && nodeIds.Contains(a.OwnerId) && a.Kind != AttachmentKind.Image)
                .OrderBy(a => a.CreatedAt).ThenBy(a => a.Id)
                .Select(a => new { a.OwnerId, File = new ComponentFileResponse(a.Id, a.FileName, a.Size) })
                .ToListAsync(cancellationToken))
            .ToLookup(a => a.OwnerId, a => a.File);
        var company = await db.CompanyProfiles.AsNoTracking().Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        PurchaseResponse One(PurchaseRequest p)
        {
            var node = p.NodeId is { } nodeId ? nodes.GetValueOrDefault(nodeId) : null;
            var project = p.ProjectId is { } projectId ? projects.GetValueOrDefault(projectId) : null;
            var component = node is null ? null : new PurchaseComponentResponse(node.Code, node.Name, project?.Name ?? string.Empty, [.. files[node.Id]]);
            return Build(p, today, suppliers, node?.Code, project?.Code, component, company);
        }

        return [.. requests.Select(One)];
    }

    private static PurchaseResponse Build(
        PurchaseRequest p, DateOnly today, IReadOnlyDictionary<Guid, string> suppliers, string? nodeCode, string? projectCode,
        PurchaseComponentResponse? component, string company)
    {
        string Name(Guid id) => suppliers.GetValueOrDefault(id, string.Empty);

        var quotes = p.Quotes.OrderBy(q => q.Id).ToList();
        var results = p.Mcdm.Evaluate(quotes.Select(q => q.Id));
        var current = p.CurrentStageIndex;
        return new PurchaseResponse(
            p.Id, p.Number, p.Title, p.Kind, p.ProjectId, projectCode, p.NodeId, nodeCode, p.MaterialId, p.WarehouseId, p.Quantity, p.Unit, p.Priority,
            p.SupplierId, p.SupplierId is { } sid ? Name(sid) : null, p.UnitPrice, p.Eta, p.RevisedEta, p.QualityResult, p.CorrectiveAction,
            current >= PurchaseRequest.StageCount ? null : (PurchaseStageKey)current,
            p.Stages.Count(x => x.Done), p.Progress, PurchaseLabels.Status(p), p.IsCompleted, p.ResearchDays(today), p.EtaDelayDays(today), p.IsDelayedOn(today),
            p.Contacts.Count(c => c.IsOverdueOn(today)),
            [.. p.Stages.OrderBy(x => x.Position).Select(x => new PurchaseStageResponse(x.Key, x.Position, PurchaseLabels.Stage(x.Key), x.Done, x.Date, x.StartDate, x.Note, x.Skipped))],
            [.. p.Contacts.OrderBy(c => c.Id).Select(c => new PurchaseContactResponse(
                c.Id, c.RfqNumber, c.SupplierId, Name(c.SupplierId), c.ContactedAt, c.Channel, c.ExpectedReplyDate, c.Note, c.Replied, c.IsOverdueOn(today)))],
            [.. quotes.Select(q => new PurchaseQuoteResponse(
                q.Id, q.SupplierId, Name(q.SupplierId), q.UnitPrice, q.LeadTimeDays, q.ShippingCost, q.PaymentTerms, q.Warranty, q.ValidUntil, q.ReceivedAt,
                q.Channel, q.Note, q.Total, q.OfferedQuantity, q.OfferedQuantity >= p.Quantity,
                p.Awards.SingleOrDefault(a => a.QuoteId == q.Id)?.Quantity))],
            new PurchaseMcdmResponse(p.Mcdm.Criteria, p.Mcdm.Scores, results),
            p.CreatedAt, p.Version, p.CustomFields,
            [.. p.Awards.OrderBy(a => a.Id).Select(a => new PurchaseAwardResponse(
                a.Id, a.QuoteId, a.SupplierId, Name(a.SupplierId), a.Quantity, p.PriceOf(a), a.PoNumber, a.PoDate, a.PoNote, a.Eta, a.RevisedEta,
                a.Eta is { } planned && a.RevisedEta is { } revised ? revised.DayNumber - planned.DayNumber : 0, a.IsDelayedOn(today),
                a.ArrivedOn, a.ArrivalNote, a.QualityResult, a.QualityDate, a.QualityNote, a.CorrectiveAction, a.ReceivedOn))],
            p.UncoveredQuantity,
            [.. p.EtaRevisions.OrderBy(r => r.Id).Select(r => new EtaRevisionResponse(r.Id, r.AwardId, r.PreviousDate, r.NewDate, r.Reason, r.CreatedAt))],
            component, company);
    }
}
