using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseContact;

/// <summary>A supplier that was asked for a quotation: when, how, and the date a reply is expected.</summary>
public sealed record AddPurchaseContactCommand(
    Guid Id,
    Guid SupplierId,
    DateOnly ContactedAt,
    ContactChannel Channel,
    DateOnly? ExpectedReplyDate,
    string? Note,
    uint ExpectedVersion) : ICommand<PurchaseResponse>;
