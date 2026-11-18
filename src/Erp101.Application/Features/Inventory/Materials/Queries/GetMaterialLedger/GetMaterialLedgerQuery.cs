using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;

/// <summary>The card's history with running balances, and the batches still on hand with their expiry (S4).</summary>
public sealed record GetMaterialLedgerQuery(Guid Id) : IQuery<MaterialLedgerResponse>;
