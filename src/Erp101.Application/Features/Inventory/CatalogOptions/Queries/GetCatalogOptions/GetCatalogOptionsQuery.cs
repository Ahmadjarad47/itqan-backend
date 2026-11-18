using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.CatalogOptions.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Queries.GetCatalogOptions;

/// <summary>Both lists, or one when <paramref name="List"/> is given; ordered by list then name.</summary>
public sealed record GetCatalogOptionsQuery(CatalogList? List) : IQuery<IReadOnlyList<CatalogOptionResponse>>;
