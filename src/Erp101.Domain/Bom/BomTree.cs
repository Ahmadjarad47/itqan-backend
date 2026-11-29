using Erp101.Domain.Common;

namespace Erp101.Domain.Bom;

/// <summary>
/// Read-only index over one project's nodes (same rules as the front end's <c>BomTree</c>).
/// Levels come from depth, so the number of levels is unlimited. Siblings are ordered by code (ATL-2 before ATL-10).
/// </summary>
public sealed class BomTree
{
    /// <summary>
    /// Deepest level a node may be added at (same value as the front end's <c>MAX_BOM_DEPTH</c>). Real products stay far below it;
    /// without a cap, one employee with bom.edit could chain thousands of levels and make the recursive walks overflow the stack.
    /// </summary>
    public const int MaxDepth = 100;

    private readonly Dictionary<Guid, BomNode> _byId;
    private readonly Dictionary<Guid, List<BomNode>> _children = [];

    public BomTree(IEnumerable<BomNode> nodes)
    {
        _byId = nodes.ToDictionary(n => n.Id);
        foreach (var node in _byId.Values)
        {
            if (node.ParentId is { } parentId)
            {
                if (!_children.TryGetValue(parentId, out var siblings))
                {
                    _children[parentId] = siblings = [];
                }

                siblings.Add(node);
            }
        }

        foreach (var siblings in _children.Values)
        {
            siblings.Sort((a, b) => CodeComparer.Instance.Compare(a.Code, b.Code));
        }
    }

    public BomNode? Root => _byId.Values.FirstOrDefault(n => n.IsRoot);

    public int Count => _byId.Count;

    public IReadOnlyCollection<BomNode> Nodes => _byId.Values;

    public BomNode? Node(Guid id) => _byId.GetValueOrDefault(id);

    public IReadOnlyList<BomNode> Children(Guid id) => _children.TryGetValue(id, out var children) ? children : [];

    /// <summary>From the root down to (and including) the node.</summary>
    public IReadOnlyList<BomNode> Path(Guid id)
    {
        var path = new List<BomNode>();
        var current = Node(id);
        while (current is not null)
        {
            path.Add(current);
            current = current.ParentId is { } parentId ? Node(parentId) : null;
        }

        path.Reverse();
        return path;
    }

    public int Level(Guid id) => Math.Max(0, Path(id).Count - 1);

    /// <summary>Everything below the node, depth first.</summary>
    public IReadOnlyList<BomNode> Descendants(Guid id)
    {
        var result = new List<BomNode>();
        Visit(id);
        return result;

        void Visit(Guid parentId)
        {
            foreach (var child in Children(parentId))
            {
                result.Add(child);
                Visit(child.Id);
            }
        }
    }

    /// <summary>Units of this node in one end product: the product of the quantities along the path, without the root.</summary>
    /// <remarks>Never above <see cref="Limits.MaxQuantity"/>: changes that would exceed it are refused, and a tree saved
    /// before that rule is cut to it instead of overflowing.</remarks>
    public decimal QuantityPerEndProduct(Guid id) =>
        Path(id).Skip(1).Aggregate(1m, (total, node) => Math.Min(total * node.Quantity, Limits.MaxQuantity));

    /// <summary>
    /// Whether a child of <paramref name="parentId"/> with this quantity, or anything below it, would need more than
    /// <see cref="Limits.MaxQuantity"/> units per end product. <paramref name="nodeId"/> is null for a new child.
    /// </summary>
    public bool ExceedsQuantityLimit(Guid parentId, decimal quantity, Guid? nodeId)
    {
        var start = QuantityPerEndProduct(parentId) * quantity;
        if (start > Limits.MaxQuantity)
        {
            return true;
        }

        var pending = new Stack<(Guid Id, decimal Units)>();
        if (nodeId is { } id)
        {
            pending.Push((id, start));
        }

        while (pending.TryPop(out var current))
        {
            foreach (var child in Children(current.Id))
            {
                var units = current.Units * child.Quantity;
                if (units > Limits.MaxQuantity)
                {
                    return true;
                }

                pending.Push((child.Id, units));
            }
        }

        return false;
    }

    /// <summary>Number of levels below the root (0 when the tree is the root alone).</summary>
    public int Depth() => Root is { } root ? Descendants(root.Id).Select(n => Level(n.Id)).DefaultIfEmpty(0).Max() : 0;

    /// <summary>The whole tree, depth first from the root, each node with its level.</summary>
    public IReadOnlyList<(BomNode Node, int Level)> Flatten()
    {
        if (Root is not { } root)
        {
            return [];
        }

        var result = new List<(BomNode, int)> { (root, 0) };
        Visit(root.Id, 1);
        return result;

        void Visit(Guid parentId, int level)
        {
            foreach (var child in Children(parentId))
            {
                result.Add((child, level));
                Visit(child.Id, level + 1);
            }
        }
    }

    /// <summary>
    /// B5: the code suggested for a new child. Under the root: <c>&lt;root prefix&gt;-&lt;n&gt;</c> (ATL-200 → ATL-1);
    /// deeper: <c>&lt;parent code&gt;.&lt;n&gt;</c> (ATL-1 → ATL-1.1). <c>n</c> is the first number whose code is not
    /// taken anywhere, so a deleted sibling's code is reused instead of colliding.
    /// </summary>
    public static string SuggestChildCode(BomNode parent, IReadOnlySet<string> takenCodes)
    {
        var prefix = ChildCodePrefix(parent);
        var n = 1;
        while (takenCodes.Contains($"{prefix}{n}"))
        {
            n++;
        }

        return $"{prefix}{n}";
    }

    /// <summary>The part of every suggested child code before the number.</summary>
    public static string ChildCodePrefix(BomNode parent) =>
        parent.IsRoot ? $"{parent.Code.Split('-')[0]}-" : $"{parent.Code}.";
}
