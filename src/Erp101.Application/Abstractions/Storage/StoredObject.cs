namespace Erp101.Application.Abstractions.Storage;

/// <summary>One object of the store: its key and size in bytes.</summary>
public sealed record StoredObject(string Key, long Size);
