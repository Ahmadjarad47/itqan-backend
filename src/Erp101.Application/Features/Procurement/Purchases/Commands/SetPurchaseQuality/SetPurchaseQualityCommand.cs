using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseQuality;

/// <summary>R14: a failed result needs a corrective action; any other result clears it. A null result clears the check.</summary>
public sealed record SetPurchaseQualityCommand(Guid Id, QualityResult? Result, string? CorrectiveAction, uint ExpectedVersion) : ICommand<PurchaseResponse>;
