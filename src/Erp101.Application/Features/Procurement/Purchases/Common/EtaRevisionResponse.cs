namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary><paramref name="AwardId"/> is null for a change made while the request had no award.</summary>
public sealed record EtaRevisionResponse(
    Guid Id,
    Guid? AwardId,
    DateOnly? PreviousDate,
    DateOnly? NewDate,
    string Reason,
    DateTimeOffset ChangedAt);
