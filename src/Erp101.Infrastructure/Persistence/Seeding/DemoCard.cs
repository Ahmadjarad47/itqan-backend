using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>A demo product card; see <see cref="DemoInventory.Cards"/>.</summary>
internal sealed record DemoCard(
    string Code,
    string Name,
    MaterialKind Kind,
    UnitOfMeasure Unit,
    decimal UnitCost,
    decimal Min,
    decimal Max,
    string Category,
    string Nature,
    CostMethod Method,
    decimal Margin,
    (string Warehouse, int Shelf, decimal Quantity)[] Locations,
    bool Idle = false,
    (int? First, int? Second)? Expiry = null);
