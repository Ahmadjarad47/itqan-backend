using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionById;

/// <summary>The requisition with its lines and, while open, the stock and suggested place for issuing each line.</summary>
public sealed record GetRequisitionByIdQuery(Guid Id) : IQuery<RequisitionResponse>;
