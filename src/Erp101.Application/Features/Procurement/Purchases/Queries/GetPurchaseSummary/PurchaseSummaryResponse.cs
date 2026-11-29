namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchaseSummary;

/// <summary>
/// Figures over every purchase request. <c>CommittedValue</c> adds quantity × unit price of the requests with an approved price.
/// </summary>
public sealed record PurchaseSummaryResponse(
    int All, int Open, int AwaitingQuotes, int Incoming, int Late, int Completed, int WithoutProject, decimal CommittedValue);
