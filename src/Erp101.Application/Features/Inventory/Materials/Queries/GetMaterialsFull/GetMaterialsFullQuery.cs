using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialsFull;

/// <summary><c>GET materials?view=full</c>: the same filters, order and paging as the list; each item is what <c>GET materials/{id}</c> returns (locations and version).</summary>
public sealed record GetMaterialsFullQuery(GetMaterialsQuery Filter) : IQuery<PagedList<MaterialResponse>>;
