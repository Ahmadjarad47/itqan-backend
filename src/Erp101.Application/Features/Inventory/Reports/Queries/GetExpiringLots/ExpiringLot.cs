using Erp101.Application.Features.Inventory.Reports.Common;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetExpiringLots;

/// <summary><see cref="Days"/> until expiry; negative when already expired. <see cref="Reference"/> is the receipt's document.</summary>
public sealed record ExpiringLot(ReportItem Item, decimal Quantity, DateOnly ExpiryDate, int Days, string Reference);
