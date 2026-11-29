namespace Erp101.Application.Abstractions.Data;

/// <summary>How a row is locked until the transaction ends.</summary>
public enum RowLock
{
    /// <summary>For a request that relies on the row staying there (it uses or references it). Many can hold it at once.</summary>
    Share = 0,

    /// <summary>For a request that removes or moves the row. It waits for every holder, and they wait for it.</summary>
    Update = 1,
}
