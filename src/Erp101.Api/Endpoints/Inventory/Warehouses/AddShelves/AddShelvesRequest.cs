namespace Erp101.Api.Endpoints.Inventory.Warehouses.AddShelves;

/// <summary>Either one shelf (<see cref="Code"/>, <see cref="Name"/>) or a range (<see cref="Prefix"/>, <see cref="Count"/>).</summary>
public sealed record AddShelvesRequest(string? Code = null, string? Name = null, string? Prefix = null, int? Count = null);
