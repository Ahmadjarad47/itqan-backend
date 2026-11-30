namespace Erp101.Infrastructure.Persistence.Locking;

/// <summary>The last number given for a key. Written only by <see cref="NumberSequence"/>; in the model so the table is created with the schema.</summary>
internal sealed class NumberCounter
{
    public string Key { get; set; } = string.Empty;

    public int Value { get; set; }
}
