namespace Erp101.Domain.Procurement;

/// <summary>A quote's weighted score (0 to 100) and its rank (1 is best; equal scores share a rank).</summary>
public sealed record McdmScore(Guid QuoteId, decimal Score, int Rank);
