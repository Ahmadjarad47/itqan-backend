using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 05 §6. Development only (<c>Seed:Demo</c>): the front end's 6 warehouses with shelves, 10 list options and
/// 15 cards with a realistic history built like <c>seedInventory</c> (two invoices per location, issues for active
/// cards, expiry dates on two). Movements go through <see cref="StockPosting"/>, so stock and costs are the real ones.
/// Idempotent: only when there are no cards yet.
/// </summary>
public static class InventorySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Demo"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (await db.Materials.IgnoreQueryFilters().AnyAsync(cancellationToken) || await db.Warehouses.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var storekeeper = await db.Employees.Where(e => e.Email == "u-store@factory.example").Select(e => (Guid?)e.Id).SingleOrDefaultAsync(cancellationToken);
        var warehouses = new Dictionary<string, Warehouse>();
        var index = 0;
        foreach (var w in DemoInventory.Warehouses)
        {
            var warehouse = Warehouse.Create(w.Code, w.Name, w.Address, w.Phones, storekeeper, w.Parent is null ? null : warehouses[w.Parent].Id, Id("8008", ++index));
            warehouse.AddShelfRange(w.Prefix, w.Shelves);
            warehouses[w.Key] = warehouse;
            db.Warehouses.Add(warehouse);
        }

        index = 0;
        var options = DemoInventory.Options.ToDictionary(o => o.Key, o => CatalogOption.Create(o.List, o.Name, o.Code, Id("8009", ++index)));
        db.CatalogOptions.AddRange(options.Values);
        await db.SaveChangesAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        index = 0;
        var n = 0;
        foreach (var card in DemoInventory.Cards)
        {
            var material = Material.Create(
                new MaterialCard(card.Code, card.Name, card.Kind, card.Unit, card.Min, card.Max, options[card.Category].Id, options[card.Nature].Id,
                    card.Method, MarginType.Percent, card.Margin, string.Empty),
                card.UnitCost,
                Id("800a", ++index));
            db.Materials.Add(material);

            var history = new List<StockMovement>();
            var places = card.Locations.Select(l => (Warehouse: warehouses[l.Warehouse], Shelf: Shelf(warehouses[l.Warehouse], l.Shelf), l.Quantity)).ToList();
            var issued = card.Idle ? 0 : Math.Round(places[0].Quantity * 0.35m);
            for (var li = 0; li < places.Count; li++)
            {
                var (warehouse, shelf, quantity) = places[li];
                var total = quantity + (li == 0 ? issued : 0);
                var first = Math.Round(total * 0.6m);
                var invoice = 2400 + ((index - 1) * 2);
                Post(material, history, StockMovement.Receipt(
                    material.Id, warehouse.Id, shelf, first, Math.Round(card.UnitCost * 0.95m, 3), today.AddDays(-110 + li), At(today.AddDays(-110 + li), ++n),
                    ReceiptSource.Invoice, $"INV-{invoice}", $"فاتورة شراء INV-{invoice}", card.Expiry?.First is { } e1 ? today.AddDays(e1) : null));
                var second = today.AddDays(card.Idle ? -105 : -48 + li);
                Post(material, history, StockMovement.Receipt(
                    material.Id, warehouse.Id, shelf, total - first, Math.Round(card.UnitCost * 1.05m, 3), second, At(second, ++n),
                    ReceiptSource.Invoice, $"INV-{invoice + 1}", $"فاتورة شراء INV-{invoice + 1}", card.Expiry?.Second is { } e2 ? today.AddDays(e2) : null));
            }

            if (issued > 0)
            {
                var firstOut = Math.Round(issued * 0.6m);
                foreach (var (quantity, offset, document) in new[] { (firstOut, -20, "MR-2026-001"), (issued - firstOut, -4, "MR-2026-004") })
                {
                    var date = today.AddDays(offset);
                    Post(material, history, StockMovement.Outgoing(
                        material.Id, StockMovementType.Issue, places[0].Warehouse.Id, places[0].Shelf, quantity, date, At(date, ++n),
                        document, $"طلب احتياج {document}", null));
                }
            }

            db.StockMovements.AddRange(history);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static void Post(Material material, List<StockMovement> history, StockMovement movement)
    {
        var posted = StockPosting.Post(material, history, [movement], StockDates.LatestToday(DateTimeOffset.UtcNow));
        if (posted.IsFailure)
        {
            throw new InvalidOperationException($"Demo seed movement refused: {posted.Error.Description}");
        }

        history.Add(movement);
    }

    private static Guid Shelf(Warehouse warehouse, int number) => warehouse.Shelves.OrderBy(s => s.Code).ElementAt(number - 1).Id;

    private static DateTimeOffset At(DateOnly date, int n) => new(date.ToDateTime(new TimeOnly(7 + (n % 3), 0)), TimeSpan.Zero);

    private static Guid Id(string group, int index) => new($"01970000-0000-7000-{group}-{index:x12}");
}
