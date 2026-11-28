using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionsFull;

public sealed record RequisitionsFullResponse(RequisitionCounts Counts, PagedList<RequisitionResponse> Page);
