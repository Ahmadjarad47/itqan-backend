using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary><paramref name="Overdue"/>: the reply date passed without a quotation.</summary>
public sealed record PurchaseContactResponse(
    Guid Id,
    string RfqNumber,
    Guid SupplierId,
    string SupplierName,
    DateOnly ContactedAt,
    ContactChannel Channel,
    DateOnly? ExpectedReplyDate,
    string Note,
    bool Replied,
    bool Overdue);
