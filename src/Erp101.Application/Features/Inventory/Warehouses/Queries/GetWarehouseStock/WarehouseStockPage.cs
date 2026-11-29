using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseStock;

/// <summary>One page of rows, and the value of every matching row on all pages.</summary>
public sealed record WarehouseStockPage(decimal StockValue, PagedList<WarehouseStockRow> Page);
