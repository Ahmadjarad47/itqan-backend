namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

public sealed record SupplyRequestPage(IReadOnlyList<SupplyRequestRow> Items, int Page, int PageSize, int Total, SupplyRequestCounts Counts);
