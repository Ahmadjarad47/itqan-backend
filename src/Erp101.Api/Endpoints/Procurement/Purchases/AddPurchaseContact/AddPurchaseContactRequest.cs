using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.AddPurchaseContact;

public sealed record AddPurchaseContactRequest(Guid SupplierId, DateOnly ContactedAt, ContactChannel Channel, DateOnly? ExpectedReplyDate, string? Note);
