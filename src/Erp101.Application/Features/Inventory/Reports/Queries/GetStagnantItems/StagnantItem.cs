using Erp101.Application.Features.Inventory.Reports.Common;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetStagnantItems;

/// <summary><see cref="LastOut"/> is null when the card never went out; idle days then count from its creation.</summary>
public sealed record StagnantItem(ReportItem Item, decimal Quantity, decimal Value, DateOnly? LastOut, int IdleDays);
