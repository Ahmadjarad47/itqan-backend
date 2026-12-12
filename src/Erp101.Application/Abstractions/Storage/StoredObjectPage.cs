namespace Erp101.Application.Abstractions.Storage;

/// <summary>One page of <see cref="IFileStorage.ListKeysAsync"/>; <paramref name="NextToken"/> is null on the last page.</summary>
public sealed record StoredObjectPage(IReadOnlyList<StoredObject> Items, string? NextToken);
