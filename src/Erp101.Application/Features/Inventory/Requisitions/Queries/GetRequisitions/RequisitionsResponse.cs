using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

public sealed record RequisitionsResponse(RequisitionCounts Counts, PagedList<RequisitionListItem> Page);
