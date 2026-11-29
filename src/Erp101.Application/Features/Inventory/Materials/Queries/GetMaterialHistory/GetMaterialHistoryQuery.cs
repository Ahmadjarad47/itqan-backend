using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialHistory;

/// <summary>
/// The ledger's rows a page at a time, newest first. <c>Incoming</c> keeps the quantities that entered the stock (transfers
/// only move it).
/// </summary>
public sealed record GetMaterialHistoryQuery(Guid Id, StockMovementType? Type, bool Incoming, PageRequest Page)
    : IQuery<PagedList<LedgerRowResponse>>;
