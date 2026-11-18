using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.CatalogOptions.CreateCatalogOption;

public sealed record CreateCatalogOptionRequest(CatalogList List, string Name, string Code);
