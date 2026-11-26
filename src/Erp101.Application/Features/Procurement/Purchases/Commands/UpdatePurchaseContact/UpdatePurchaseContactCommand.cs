using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchaseContact;

/// <summary>The supplier of a contact never changes; remove it and add another. <paramref name="Replied"/> can be set by hand.</summary>
public sealed record UpdatePurchaseContactCommand(
    Guid Id,
    Guid ContactId,
    DateOnly ContactedAt,
    ContactChannel Channel,
    DateOnly? ExpectedReplyDate,
    string? Note,
    bool Replied,
    uint ExpectedVersion) : ICommand<PurchaseResponse>;
