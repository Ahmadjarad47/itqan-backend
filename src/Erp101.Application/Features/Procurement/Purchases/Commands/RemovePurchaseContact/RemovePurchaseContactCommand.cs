using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.RemovePurchaseContact;

/// <summary>Refused for the last contact while the RFQ stage is done (422 Purchase.StageBlocked).</summary>
public sealed record RemovePurchaseContactCommand(Guid Id, Guid ContactId, uint ExpectedVersion) : ICommand<PurchaseResponse>;
