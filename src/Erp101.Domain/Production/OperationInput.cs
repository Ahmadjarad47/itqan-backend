using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>
/// Something an operation consumes. Part of its operation: changed only through
/// <see cref="RoutingOperation.SetInputs"/>. <see cref="RefId"/> is a component or an operation by <see cref="Kind"/>,
/// so it has no foreign key.
/// </summary>
public sealed class OperationInput : Entity
{
    private OperationInput() { }

    internal OperationInput(Guid operationId, OperationInputKind kind, Guid refId, decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Input quantity must be greater than zero.");
        }

        OperationId = operationId;
        Kind = kind;
        RefId = refId;
        Quantity = quantity;
    }

    public Guid OperationId { get; private set; }

    public OperationInputKind Kind { get; private set; }

    public Guid RefId { get; private set; }

    public decimal Quantity { get; private set; }
}
