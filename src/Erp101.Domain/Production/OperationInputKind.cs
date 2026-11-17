namespace Erp101.Domain.Production;

/// <summary>What an operation consumes. Raw materials (<c>material</c>) come with part 05.</summary>
public enum OperationInputKind
{
    /// <summary>A component of the product tree below the operation's component.</summary>
    Component = 0,

    /// <summary>The output of another operation (earlier in the route, or of a direct child's route).</summary>
    Operation = 1,
}
