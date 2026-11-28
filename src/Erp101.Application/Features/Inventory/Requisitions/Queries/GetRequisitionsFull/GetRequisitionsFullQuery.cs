using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionsFull;

/// <summary>
/// <c>GET requisitions?view=full</c>: the same filters, counts, order and paging as the list; each item is what
/// <c>GET requisitions/{id}</c> returns (lines, stock hints and version).
/// </summary>
public sealed record GetRequisitionsFullQuery(GetRequisitionsQuery Filter) : IQuery<RequisitionsFullResponse>;
