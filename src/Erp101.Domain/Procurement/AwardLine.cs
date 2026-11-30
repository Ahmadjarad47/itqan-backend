namespace Erp101.Domain.Procurement;

/// <summary>One line of the awards sent by the client: the quote and the quantity given to it.</summary>
public sealed record AwardLine(Guid QuoteId, decimal Quantity);
