using Erp101.Domain.Bom;

namespace Erp101.Api.Endpoints.Bom.Nodes.SetSourcingDecision;

/// <summary><see cref="Decision"/> null means undecided.</summary>
public sealed record SetSourcingDecisionRequest(SourcingDecision? Decision, decimal? PurchaseUnitPrice);
