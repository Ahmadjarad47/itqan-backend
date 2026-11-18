using Erp101.Application.Features.Inventory.Reports.Common;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetMovingItems;

public sealed record MovingItem(ReportItem Item, decimal InQuantity, decimal OutQuantity, int Count);
