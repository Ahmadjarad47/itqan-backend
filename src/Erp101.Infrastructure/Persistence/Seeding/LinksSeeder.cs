using Erp101.Domain.Inventory;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 05b §6. Development only (<c>Seed:Demo</c>), after cards, trees and routes exist: requisitions, operation
/// material inputs and consumables, and component materials. Completed demo operations are marked as already
/// posted, without movements, so the 05a demo balances stay the front end's. Each group is added only when empty.
/// </summary>
public static class LinksSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Demo"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cards = await db.Materials.ToDictionaryAsync(m => m.Code, m => m.Id, cancellationToken);
        if (cards.Count == 0)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await RequisitionsAsync(db, cards, today, cancellationToken);
        await OperationsAsync(db, cards, cancellationToken);
        await NodeMaterialsAsync(db, cards, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task RequisitionsAsync(ApplicationDbContext db, Dictionary<string, Guid> cards, DateOnly today, CancellationToken cancellationToken)
    {
        if (await db.Requisitions.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var index = 0;
        foreach (var r in DemoLinks.Requisitions)
        {
            var requisition = Requisition.Create(
                RequisitionOrigin.System,
                r.Number,
                new RequisitionData(
                    new Guid($"01970000-0000-7000-8001-00000000000{r.Department}"),
                    r.Requester,
                    new Guid($"01970000-0000-7000-8005-00000000000{r.Project}"),
                    today.AddDays(r.Requested),
                    today.AddDays(r.Due),
                    new Guid($"01970000-0000-7000-8008-{r.Warehouse:x12}"),
                    r.Notes,
                    [.. r.Lines.Select(l => (cards[l.Code], l.Quantity, l.Note))]),
                new Guid($"01970000-0000-7000-800b-{++index:x12}"));

            // Walk the allowed steps to the demo status (Q3).
            RequisitionStatus[] path = r.Status switch
            {
                RequisitionStatus.Preparing => [RequisitionStatus.Preparing],
                RequisitionStatus.Ready => [RequisitionStatus.Preparing, RequisitionStatus.Ready],
                _ => [],
            };
            foreach (var step in path)
            {
                requisition.ChangeStatus(step);
            }

            if (r.Status == RequisitionStatus.Delivered)
            {
                requisition.MarkDelivered(today.AddDays(r.Due));
            }

            db.Requisitions.Add(requisition);
        }
    }

    private static async Task OperationsAsync(ApplicationDbContext db, Dictionary<string, Guid> cards, CancellationToken cancellationToken)
    {
        if (await db.Operations.IgnoreQueryFilters().AnyAsync(o => o.Consumables.Any() || o.Inputs.Any(i => i.Kind == OperationInputKind.Material), cancellationToken))
        {
            return;
        }

        var codes = DemoLinks.Operations.Select(o => o.Node).Distinct().ToList();
        var nodes = await db.BomNodes.Where(n => codes.Contains(n.Code)).ToDictionaryAsync(n => n.Code, n => n.Id, cancellationToken);
        var nodeIds = nodes.Values.ToList();
        var operations = await db.Operations.Include(o => o.Inputs).Include(o => o.Consumables)
            .Where(o => nodeIds.Contains(o.NodeId))
            .ToListAsync(cancellationToken);

        foreach (var (node, sequence, raw, consumables) in DemoLinks.Operations)
        {
            var operation = nodes.TryGetValue(node, out var nodeId) ? operations.Find(o => o.NodeId == nodeId && o.Sequence == sequence) : null;
            if (operation is null)
            {
                continue;
            }

            if (raw.Length > 0)
            {
                operation.SetInputs(operation.Inputs
                    .Select(i => (i.Kind, i.RefId, i.Quantity))
                    .Concat(raw.Select(r => (OperationInputKind.Material, cards[r.Code], r.Quantity))));
            }

            if (consumables.Length > 0)
            {
                operation.SetConsumables(consumables.Select(c => (cards[c.Code], c.Quantity)));
            }
        }

        // Completed demo operations count as already posted (no movements), as the front end's seed.
        foreach (var done in operations.Where(o => o.Completed))
        {
            done.MarkConsumablesPosted();
        }
    }

    private static async Task NodeMaterialsAsync(ApplicationDbContext db, Dictionary<string, Guid> cards, CancellationToken cancellationToken)
    {
        if (await db.BomNodes.IgnoreQueryFilters().AnyAsync(n => n.Materials.Any(), cancellationToken))
        {
            return;
        }

        var codes = DemoLinks.NodeMaterials.Select(m => m.Node).Distinct().ToList();
        var nodes = await db.BomNodes.Include(n => n.Materials).Where(n => codes.Contains(n.Code)).ToDictionaryAsync(n => n.Code, cancellationToken);
        foreach (var group in DemoLinks.NodeMaterials.GroupBy(m => m.Node))
        {
            if (nodes.TryGetValue(group.Key, out var node))
            {
                node.SetMaterials(group.Select(m => (cards[m.Material], m.Quantity)));
            }
        }
    }
}
