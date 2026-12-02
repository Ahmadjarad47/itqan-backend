namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>C21: after the reservation the free stock of this card is under its minimum.</summary>
public sealed record LevelWarning(Guid MaterialId, string Code, string Name, decimal Available, decimal MinStock);
