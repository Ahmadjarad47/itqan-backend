using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplySuggestions;

/// <summary>
/// R15: one page of the cards below their minimum, each with the quantity to order and its open supply request, if any.
/// <paramref name="HasOpenRequest"/> keeps only the cards with (or without) one; <paramref name="Search"/> matches code or name.
/// </summary>
public sealed record GetSupplySuggestionsQuery(string? Search, bool? HasOpenRequest, PageRequest Page) : IQuery<PagedList<SupplySuggestion>>;
