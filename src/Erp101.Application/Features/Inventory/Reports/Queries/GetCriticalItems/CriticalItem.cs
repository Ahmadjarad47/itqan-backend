using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetCriticalItems;

/// <summary><see cref="Quantity"/> is in the chosen warehouse; <see cref="Level"/> uses <see cref="Stock"/>, the total (limits are per card).</summary>
public sealed record CriticalItem(ReportItem Item, decimal Quantity, decimal Stock, decimal MinStock, decimal MaxStock, StockLevel Level);
