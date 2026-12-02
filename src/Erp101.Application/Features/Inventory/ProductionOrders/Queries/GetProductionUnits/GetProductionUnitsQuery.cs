using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionUnits;

/// <summary>The serial units across the projects, newest numbers first, one page (projects.view). <paramref name="State"/> keeps one status.</summary>
public sealed record GetProductionUnitsQuery(SerialUnitStatus? State, Guid? ProjectId, PageRequest Page) : IQuery<PagedList<ProductionUnitItem>>;
