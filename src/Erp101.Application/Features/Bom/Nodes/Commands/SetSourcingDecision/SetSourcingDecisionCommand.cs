using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetSourcingDecision;

/// <summary>
/// Make, buy or undecided (null), and the purchase unit price (bom.decide). For now the decision is only stored;
/// part 06 reacts to <see cref="SourcingDecided"/> to open or drop the purchase request.
/// </summary>
public sealed record SetSourcingDecisionCommand(Guid Id, SourcingDecision? Decision, decimal? PurchaseUnitPrice, uint ExpectedVersion)
    : ICommand<BomNodeResponse>;
