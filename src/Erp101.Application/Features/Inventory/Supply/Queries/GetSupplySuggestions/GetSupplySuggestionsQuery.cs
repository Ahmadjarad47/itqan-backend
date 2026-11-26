using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplySuggestions;

/// <summary>R15: the cards below their minimum, each with the quantity to order and its open supply request, if any.</summary>
public sealed record GetSupplySuggestionsQuery : IQuery<IReadOnlyList<SupplySuggestion>>;
