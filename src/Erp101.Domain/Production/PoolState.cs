namespace Erp101.Domain.Production;

/// <summary>State of a make component in the production pool (R14).</summary>
public enum PoolState
{
    /// <summary>No operations yet.</summary>
    Unplanned = 0,

    Running = 1,

    /// <summary>An unfinished operation is past its latest finish.</summary>
    Late = 2,

    /// <summary>Every operation is completed.</summary>
    Done = 3,
}
