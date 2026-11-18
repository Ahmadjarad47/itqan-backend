namespace Erp101.Domain.Production;

/// <summary>What an operation consumes.</summary>
public enum OperationInputKind
{
    /// <summary>A component of the product tree below the operation's component.</summary>
    Component = 0,

    /// <summary>The output of another operation (earlier in the route, or of a direct child's route).</summary>
    Operation = 1,

    /// <summary>A raw material card (spec 05b, P1). Issued by requisitions, not deducted on completion.</summary>
    Material = 2,
}
