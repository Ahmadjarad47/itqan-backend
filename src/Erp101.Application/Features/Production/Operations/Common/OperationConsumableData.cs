namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>A consumable card and how much of it one produced unit uses (spec 05b).</summary>
public sealed record OperationConsumableData(Guid MaterialId, decimal Quantity);
