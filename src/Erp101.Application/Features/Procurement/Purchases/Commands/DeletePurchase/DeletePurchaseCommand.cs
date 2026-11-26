using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.DeletePurchase;

/// <summary>R11: only while no stage is done (409 Purchase.Started).</summary>
public sealed record DeletePurchaseCommand(Guid Id, uint ExpectedVersion) : ICommand;
