using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>One requested card and quantity. Part of its <see cref="Requisition"/>.</summary>
public sealed class RequisitionLine : Entity
{
    public const int NoteMaxLength = 300;

    private RequisitionLine() { }

    internal RequisitionLine(Guid requisitionId, Guid materialId, decimal quantity, string note)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Requested quantity must be greater than zero (Q2).");
        }

        RequisitionId = requisitionId;
        MaterialId = materialId;
        Quantity = quantity;
        Note = note.Trim();
    }

    public Guid RequisitionId { get; private set; }

    public Guid MaterialId { get; private set; }

    public decimal Quantity { get; private set; }

    public string Note { get; private set; } = string.Empty;
}
