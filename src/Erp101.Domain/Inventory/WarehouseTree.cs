namespace Erp101.Domain.Inventory;

/// <summary>
/// The warehouse hierarchy as lookup tables, built once from (id, parent) pairs: a subtree is walked through a
/// parent-to-children table and the chain above a warehouse through a child-to-parent table, so neither rescans the list.
/// </summary>
public sealed class WarehouseTree
{
    private readonly Dictionary<Guid, Guid?> _parents;
    private readonly ILookup<Guid, Guid> _children;

    public WarehouseTree(IEnumerable<(Guid Id, Guid? ParentId)> warehouses)
    {
        _parents = warehouses.ToDictionary(w => w.Id, w => w.ParentId);
        _children = _parents.Where(w => w.Value is not null).ToLookup(w => w.Value!.Value, w => w.Key);
    }

    /// <summary>The warehouse and everything below it, in time proportional to the size of that subtree.</summary>
    public HashSet<Guid> Subtree(Guid root)
    {
        var ids = new HashSet<Guid> { root };
        var pending = new Stack<Guid>();
        pending.Push(root);
        while (pending.TryPop(out var id))
        {
            foreach (var child in _children[id])
            {
                if (ids.Add(child)) // visited once, even if the data held a cycle
                {
                    pending.Push(child);
                }
            }
        }

        return ids;
    }

    /// <summary>
    /// The warehouse itself, then each warehouse above it: the subtrees it belongs to. An id that is not a warehouse of the
    /// tree yields nothing.
    /// </summary>
    public IReadOnlyList<Guid> SelfAndAncestors(Guid id)
    {
        var chain = new List<Guid>();
        var seen = new HashSet<Guid>();
        Guid? current = id;
        while (current is { } next && _parents.TryGetValue(next, out var parent) && seen.Add(next))
        {
            chain.Add(next);
            current = parent;
        }

        return chain;
    }
}
