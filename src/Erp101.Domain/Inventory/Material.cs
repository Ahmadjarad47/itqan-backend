using System.Text.Json;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Domain.Inventory;

/// <summary>
/// A product card (بطاقة المنتج) and its stock per location. Every stock change goes through here (see
/// <see cref="StockPosting"/>) and bumps <see cref="StockRevision"/>, so two movements saved at the same moment on the
/// same card conflict instead of overwriting each other's balance.
/// </summary>
public sealed class Material : AuditableEntity, ICustomizable
{
    public const int CodeMaxLength = 40;
    public const int NameMaxLength = 200;
    public const int NotesMaxLength = 2000;

    private readonly List<StockLocation> _locations = [];

    private Material() { }

    private Material(Guid id) : base(id) { }

    /// <summary>Custom field values keyed by definition id (spec 08).</summary>
    public IReadOnlyDictionary<string, JsonElement> CustomFields { get; private set; } = CustomFieldValues.None;

    public void SetCustomFields(IReadOnlyDictionary<string, JsonElement> values) => CustomFields = values;

    /// <summary>Unique (M1), e.g. RAW-MEC-0007.</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public MaterialKind Kind { get; private set; }

    public UnitOfMeasure Unit { get; private set; }

    public decimal MinStock { get; private set; }

    /// <summary>0 means no maximum.</summary>
    public decimal MaxStock { get; private set; }

    public Guid? CategoryId { get; private set; }

    public Guid? NatureId { get; private set; }

    public CostMethod CostMethod { get; private set; }

    public MarginType MarginType { get; private set; }

    public decimal MarginValue { get; private set; }

    public string Notes { get; private set; } = string.Empty;

    /// <summary>Cost of one unit now, refreshed from the ledger after every movement (S4, S8).</summary>
    public decimal UnitCost { get; private set; }

    public int StockRevision { get; private set; }

    public IReadOnlyCollection<StockLocation> Locations => _locations.AsReadOnly();

    public decimal Stock => _locations.Sum(l => l.Quantity);

    /// <summary>
    /// Spec 13, C19: the part of the stock held for production orders (their reservations not yet consumed or released). Kept in step
    /// with the reservations by the order handlers, under a lock on this card.
    /// </summary>
    public decimal Reserved { get; private set; }

    /// <summary>C19: what is free to be reserved or issued.</summary>
    public decimal Available => Stock - Reserved;

    /// <summary>Spec 13: moves the hold by a signed quantity. It never goes below zero.</summary>
    public void AddReserved(decimal delta)
    {
        var next = Reserved + delta;
        Reserved = Math.Max(0, next);
        StockRevision++;
    }

    /// <summary>Unit cost plus the profit margin (amount or percent).</summary>
    public decimal SellingPrice => MarginType == MarginType.Percent ? UnitCost * (1 + (MarginValue / 100)) : UnitCost + MarginValue;

    public StockLevel Level => StockLevels.Of(Stock, MinStock, MaxStock);

    /// <summary><paramref name="unitCost"/> is the cost used until the first receipt. <paramref name="id"/> is only given by the seed.</summary>
    public static Material Create(MaterialCard card, decimal unitCost, Guid? id = null)
    {
        var material = id is { } fixedId ? new Material(fixedId) : new Material();
        material.Update(card);
        material.UnitCost = unitCost < 0 ? throw new ArgumentOutOfRangeException(nameof(unitCost)) : unitCost;
        return material;
    }

    /// <summary>M3. A new cost method is applied by the caller re-reading the ledger (S8).</summary>
    public void Update(MaterialCard card)
    {
        if (card.MinStock < 0 || card.MaxStock < 0 || card.MarginValue < 0 || (card.MaxStock > 0 && card.MaxStock < card.MinStock))
        {
            throw new ArgumentOutOfRangeException(nameof(card), "Stock limits and margin must be valid (M3).");
        }

        Code = card.Code.Trim().ToUpperInvariant();
        Name = card.Name.Trim();
        Kind = card.Kind;
        Unit = card.Unit;
        MinStock = card.MinStock;
        MaxStock = card.MaxStock;
        CategoryId = card.CategoryId;
        NatureId = card.NatureId;
        CostMethod = card.CostMethod;
        MarginType = card.MarginType;
        MarginValue = card.MarginValue;
        Notes = card.Notes.Trim();
    }

    public decimal QuantityAt(Guid warehouseId, Guid? shelfId) =>
        _locations.Find(l => l.Is(warehouseId, shelfId))?.Quantity ?? 0;

    /// <summary>M4: a designated storage place without stock.</summary>
    public void DesignateLocation(Guid warehouseId, Guid? shelfId)
    {
        if (!_locations.Exists(l => l.Is(warehouseId, shelfId)))
        {
            _locations.Add(new StockLocation(Id, warehouseId, shelfId));
            StockRevision++;
        }
    }

    public Result RemoveEmptyLocation(Guid warehouseId, Guid? shelfId)
    {
        var location = _locations.Find(l => l.Is(warehouseId, shelfId));
        if (location is null)
        {
            return MaterialErrors.LocationNotFound;
        }

        if (location.Quantity != 0)
        {
            return MaterialErrors.LocationNotEmpty;
        }

        _locations.Remove(location);
        StockRevision++;
        return Result.Success();
    }

    /// <summary>
    /// S2 without a location: the quantity taken from the fullest locations first, as (warehouse, shelf, quantity) legs.
    /// Null when the whole stock is not enough.
    /// </summary>
    public IReadOnlyList<(Guid WarehouseId, Guid? ShelfId, decimal Quantity)>? PlanDeduction(decimal quantity)
    {
        if (quantity > Stock)
        {
            return null;
        }

        var legs = new List<(Guid, Guid?, decimal)>();
        var remaining = quantity;
        foreach (var location in _locations.Where(l => l.Quantity > 0).OrderByDescending(l => l.Quantity))
        {
            if (remaining <= 0)
            {
                break;
            }

            var taken = Math.Min(location.Quantity, remaining);
            legs.Add((location.WarehouseId, location.ShelfId, taken));
            remaining -= taken;
        }

        return legs;
    }

    /// <summary>Adds a signed quantity to a location (created when stock arrives at a new place). Only <see cref="StockPosting"/> calls it.</summary>
    internal void ApplyStock(Guid warehouseId, Guid? shelfId, decimal delta)
    {
        var location = _locations.Find(l => l.Is(warehouseId, shelfId));
        if (location is null)
        {
            location = new StockLocation(Id, warehouseId, shelfId);
            _locations.Add(location);
        }

        location.Add(delta);
        StockRevision++;
    }

    internal void SetUnitCost(decimal unitCost) => UnitCost = Math.Round(unitCost, 4);
}
