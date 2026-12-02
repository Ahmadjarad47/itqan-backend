using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>
/// The signed contract turned into work (spec 13, C17): a configuration of the product in a quantity, with the materials it needs held
/// for it. Aggregate root of its <see cref="Reservations"/>: every change goes through here and bumps <see cref="ReservationsRevision"/>,
/// so the order's version (ETag) changes with them.
/// </summary>
public sealed class ProductionOrder : AuditableEntity
{
    public const int NumberMaxLength = 40;
    public const int ContractRefMaxLength = 100;
    public const int MaxQuantity = 50;

    private readonly List<Reservation> _reservations = [];

    private ProductionOrder() { }

    private ProductionOrder(Guid id) : base(id) { }

    /// <summary>WO-YYYY-NNN.</summary>
    public string Number { get; private set; } = string.Empty;

    public Guid ProjectId { get; private set; }

    public Guid ModelId { get; private set; }

    /// <summary>Units to make, 1 to 50.</summary>
    public int Quantity { get; private set; }

    public string ContractRef { get; private set; } = string.Empty;

    public DateOnly ContractDate { get; private set; }

    public ProductionOrderStatus Status { get; private set; }

    public int ReservationsRevision { get; private set; }

    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

    /// <summary>A cancelled order holds nothing and blocks nothing.</summary>
    public bool IsActive => Status != ProductionOrderStatus.Cancelled;

    public static ProductionOrder Create(
        string number, Guid projectId, Guid modelId, int quantity, string contractRef, DateOnly contractDate, Guid? id = null)
    {
        if (quantity is < 1 or > MaxQuantity)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), $"Quantity must be between 1 and {MaxQuantity}.");
        }

        var order = id is { } fixedId ? new ProductionOrder(fixedId) : new ProductionOrder();
        order.Number = number;
        order.ProjectId = projectId;
        order.ModelId = modelId;
        order.Quantity = quantity;
        order.ContractRef = contractRef.Trim();
        order.ContractDate = contractDate;
        order.Status = ProductionOrderStatus.Reserved;
        return order;
    }

    /// <summary>C18: states how much of a card the order needs. One row per card.</summary>
    public Reservation Require(Guid materialId, decimal required)
    {
        var reservation = new Reservation(Id, materialId, required);
        _reservations.Add(reservation);
        ReservationsRevision++;
        return reservation;
    }

    /// <summary>
    /// C19, C22: takes the missing part of a card's requirement from <paramref name="available"/>. Returns what was taken, which the
    /// caller adds to <see cref="Material.Reserved"/>.
    /// </summary>
    public decimal Reserve(Guid materialId, decimal available)
    {
        var taken = _reservations.Find(r => r.MaterialId == materialId)?.Reserve(Math.Max(0, available)) ?? 0;
        if (taken > 0)
        {
            ReservationsRevision++;
        }

        return taken;
    }

    /// <summary>C24: the order took <paramref name="amount"/> of a card. Returns how much came out of its hold.</summary>
    public Result<decimal> Consume(Guid materialId, decimal amount)
    {
        if (!IsActive)
        {
            return ProductionOrderErrors.InvalidStatus;
        }

        if (_reservations.Find(r => r.MaterialId == materialId) is not { } reservation)
        {
            return ProductionOrderErrors.NoReservation;
        }

        var fromHold = reservation.Consume(amount);
        ReservationsRevision++;
        return fromHold;
    }

    /// <summary>C25: once, from <c>reserved</c>.</summary>
    public Result MarkStarted()
    {
        if (Status != ProductionOrderStatus.Reserved)
        {
            return ProductionOrderErrors.InvalidStatus;
        }

        Status = ProductionOrderStatus.InProduction;
        return Result.Success();
    }

    /// <summary>C26: gives the rest of every hold back and cancels the order. The units it already made stay.</summary>
    public Result<List<(Guid MaterialId, decimal Amount)>> Cancel()
    {
        if (!IsActive)
        {
            return ProductionOrderErrors.InvalidStatus;
        }

        var released = ReleaseAll();
        Status = ProductionOrderStatus.Cancelled;
        return Result.Success(released);
    }

    /// <summary>C26: gives back what is still held, for an order that finished its issues.</summary>
    public Result<List<(Guid MaterialId, decimal Amount)>> Release() =>
        IsActive ? Result.Success(ReleaseAll()) : ProductionOrderErrors.InvalidStatus;

    private List<(Guid MaterialId, decimal Amount)> ReleaseAll()
    {
        var released = _reservations.Select(r => (r.MaterialId, Amount: r.ReleaseHold())).Where(x => x.Amount > 0).ToList();
        ReservationsRevision++;
        return released;
    }
}
