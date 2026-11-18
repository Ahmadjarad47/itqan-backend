using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Common;

/// <summary>One dropdown option. <see cref="MaterialCount"/> is how many cards use it. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record CatalogOptionResponse(Guid Id, CatalogList List, string Name, string Code, int MaterialCount, uint Version);
