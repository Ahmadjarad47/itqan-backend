using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>
/// A consumable card an operation uses per produced unit (spec 05b). Part of its operation: changed only through
/// <see cref="RoutingOperation.SetConsumables"/>.
/// </summary>
public sealed class OperationConsumable : Entity
{
    private OperationConsumable() { }

    internal OperationConsumable(Guid operationId, Guid materialId, decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Consumable quantity must be greater than zero.");
        }

        OperationId = operationId;
        MaterialId = materialId;
        Quantity = quantity;
    }

    public Guid OperationId { get; private set; }

    public Guid MaterialId { get; private set; }

    /// <summary>Per produced unit; the operation consumes this × its lot size.</summary>
    public decimal Quantity { get; private set; }
}
