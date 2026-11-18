using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>A shelf of a warehouse, with its own code. Changed only through its <see cref="Warehouse"/>.</summary>
public sealed class Shelf : Entity
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 100;

    private Shelf() { }

    internal Shelf(Guid warehouseId, string code, string name, Guid? id = null)
        : base(id ?? Guid.CreateVersion7())
    {
        WarehouseId = warehouseId;
        Update(code, name);
    }

    public Guid WarehouseId { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    internal void Update(string code, string name)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }
}
