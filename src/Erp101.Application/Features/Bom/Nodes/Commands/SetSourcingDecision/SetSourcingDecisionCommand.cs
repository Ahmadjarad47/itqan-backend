using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetSourcingDecision;

/// <summary>
/// Make, buy or undecided (null) (bom.decide); a bought component costs the warehouse materials assigned to it (B8). In the same save, <b>buy</b> opens the component's
/// purchase request and <b>make</b> or undecided drops it while no stage is done (spec 06, R2); its id comes back as <c>purchaseId</c>.
/// </summary>
public sealed record SetSourcingDecisionCommand(Guid Id, SourcingDecision? Decision, uint ExpectedVersion)
    : ICommand<BomNodeResponse>;
