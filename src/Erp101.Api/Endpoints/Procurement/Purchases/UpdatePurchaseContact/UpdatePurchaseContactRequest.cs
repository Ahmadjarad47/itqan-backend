using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.UpdatePurchaseContact;

public sealed record UpdatePurchaseContactRequest(DateOnly ContactedAt, ContactChannel Channel, DateOnly? ExpectedReplyDate, string? Note, bool Replied);
