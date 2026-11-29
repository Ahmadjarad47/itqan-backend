using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>
/// A warehouse or sub-warehouse (<see cref="ParentId"/>), with its shelves. Aggregate root of its shelves: every shelf
/// change goes through here and bumps <see cref="ShelvesRevision"/>, so the warehouse's version (ETag) changes too.
/// </summary>
public sealed class Warehouse : AuditableEntity
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 150;
    public const int AddressMaxLength = 300;
    public const int PhonesMaxLength = 100;
    public const int MaxShelvesPerBatch = 50;
    public const int MaxShelves = 999;

    /// <summary>Levels in the hierarchy, the main warehouse included.</summary>
    public const int MaxDepth = 5;

    private readonly List<Shelf> _shelves = [];

    private Warehouse() { }

    private Warehouse(Guid id) : base(id) { }

    /// <summary>Unique (W1), e.g. WH-MET.</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public string Phones { get; private set; } = string.Empty;

    public Guid? ManagerId { get; private set; }

    /// <summary>Null for a main warehouse.</summary>
    public Guid? ParentId { get; private set; }

    public int ShelvesRevision { get; private set; }

    public IReadOnlyCollection<Shelf> Shelves => _shelves.AsReadOnly();

    /// <summary><paramref name="id"/> is only given by the seed.</summary>
    public static Warehouse Create(string code, string name, string address, string phones, Guid? managerId, Guid? parentId, Guid? id = null)
    {
        var warehouse = id is { } fixedId ? new Warehouse(fixedId) : new Warehouse();
        warehouse.Update(code, name, address, phones, managerId, parentId);
        return warehouse;
    }

    /// <summary>W2 (a parent outside its own subtree) is checked by the handler, which sees the whole hierarchy.</summary>
    public void Update(string code, string name, string address, string phones, Guid? managerId, Guid? parentId)
    {
        if (parentId == Id)
        {
            throw new ArgumentException("A warehouse cannot be its own parent.", nameof(parentId));
        }

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Address = address.Trim();
        Phones = phones.Trim();
        ManagerId = managerId;
        ParentId = parentId;
    }

    /// <summary>W3: a deleted warehouse's sub-warehouses move up to its parent.</summary>
    public void MoveUnder(Guid? parentId) => ParentId = parentId;

    /// <summary>W1: shelf codes are unique within the warehouse.</summary>
    public Result<Shelf> AddShelf(string code, string name, Guid? id = null)
    {
        if (_shelves.Count >= MaxShelves)
        {
            return WarehouseErrors.TooManyShelves;
        }

        if (HasShelfCode(code, exceptId: null))
        {
            return WarehouseErrors.ShelfCodeTaken;
        }

        var shelf = new Shelf(Id, code, name, id);
        _shelves.Add(shelf);
        ShelvesRevision++;
        return shelf;
    }

    /// <summary>W5: <c>count</c> shelves coded <c>&lt;prefix&gt;-01</c>, <c>-02</c>… skipping codes already used.</summary>
    public Result<IReadOnlyList<Shelf>> AddShelfRange(string prefix, int count)
    {
        if (count is < 1 or > MaxShelvesPerBatch)
        {
            return WarehouseErrors.InvalidShelfCount;
        }

        if (_shelves.Count + count > MaxShelves)
        {
            return WarehouseErrors.TooManyShelves;
        }

        var taken = _shelves.Select(s => s.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var codes = new List<string>(count);
        for (var n = 1; codes.Count < count; n++)
        {
            var code = $"{prefix.Trim().ToUpperInvariant()}-{n:00}";
            if (code.Length > Shelf.CodeMaxLength)
            {
                return WarehouseErrors.ShelfPrefixTooLong;
            }

            if (taken.Add(code))
            {
                codes.Add(code);
            }
        }

        var added = codes.ConvertAll(code => new Shelf(Id, code, string.Empty));
        _shelves.AddRange(added);

        ShelvesRevision++;
        return added;
    }

    public Result UpdateShelf(Guid shelfId, string code, string name)
    {
        var shelf = _shelves.Find(s => s.Id == shelfId);
        if (shelf is null)
        {
            return WarehouseErrors.ShelfNotFound;
        }

        if (HasShelfCode(code, shelfId))
        {
            return WarehouseErrors.ShelfCodeTaken;
        }

        shelf.Update(code, name);
        ShelvesRevision++;
        return Result.Success();
    }

    /// <summary>W4 (no stock on it) is checked by the handler.</summary>
    public Result RemoveShelf(Guid shelfId)
    {
        var shelf = _shelves.Find(s => s.Id == shelfId);
        if (shelf is null)
        {
            return WarehouseErrors.ShelfNotFound;
        }

        _shelves.Remove(shelf);
        ShelvesRevision++;
        return Result.Success();
    }

    private bool HasShelfCode(string code, Guid? exceptId) =>
        _shelves.Exists(s => s.Id != exceptId && string.Equals(s.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
}
