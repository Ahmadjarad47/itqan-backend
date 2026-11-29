using Erp101.Domain.Inventory;
using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>Changes to child rows leave their old and new values in audit_log, not only a counter on the parent.</summary>
[Collection(ApiCollection.Name)]
public sealed class ChildAuditTests(ApiFactory factory)
{
    [Fact]
    public async Task A_quote_price_change_keeps_the_old_and_the_new_price()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var quote = await db.Set<SupplierQuote>().OrderBy(q => q.Id).FirstAsync();
        var price = db.Entry(quote).Property(q => q.UnitPrice);
        var old = price.CurrentValue;

        price.CurrentValue = old + 7;
        await db.SaveChangesAsync();

        var row = (await RowsAsync(db, quote.Id)).Last();
        Assert.Equal(("procurement.supplier_quotes", AuditAction.Update), (row.Entity, row.Action));
        Assert.Contains("unitPrice", row.Before, StringComparison.Ordinal);
        Assert.Contains("unitPrice", row.After, StringComparison.Ordinal);

        price.CurrentValue = old;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Replaced_requisition_lines_are_kept_soft_deleted_and_audited()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var warehouse = await db.Warehouses.Select(w => w.Id).FirstAsync();
        var materials = await db.Materials.OrderBy(m => m.Id).Select(m => m.Id).Take(2).ToListAsync();
        RequisitionData Data(Guid material) => new(
            null, "audit test", null, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 2), warehouse, "", [(material, 1m, "")]);
        var requisition = Requisition.Create(RequisitionOrigin.System, $"AUD-{Guid.NewGuid():N}"[..20], Data(materials[0]));
        db.Requisitions.Add(requisition);
        await db.SaveChangesAsync();
        var oldLine = requisition.Lines.Single().Id;

        Assert.True(requisition.Update(Data(materials[1])).IsSuccess);
        await db.SaveChangesAsync();

        var kept = await db.Set<RequisitionLine>().IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(l => l.Id == oldLine);
        Assert.True(kept is { IsDeleted: true }, "the replaced line must be kept as a soft-deleted row");
        Assert.Equal([AuditAction.Insert, AuditAction.Delete], (await RowsAsync(db, oldLine)).Select(r => r.Action));

        db.Requisitions.Remove(requisition);
        await db.SaveChangesAsync();
    }

    private static Task<List<AuditLogEntry>> RowsAsync(ApplicationDbContext db, Guid id) =>
        db.Set<AuditLogEntry>().AsNoTracking().Where(e => e.EntityId == id).OrderBy(e => e.Id).ToListAsync();
}
