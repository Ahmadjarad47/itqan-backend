using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardQuality;

/// <summary>T19, R14: the quality check of one award. A failed result needs a corrective action; a null result clears the check.</summary>
public sealed record SetAwardQualityCommand(Guid Id, Guid AwardId, QualityResult? Result, DateOnly? Date, string? Note, string? CorrectiveAction, uint ExpectedVersion) : ICommand<PurchaseResponse>;
