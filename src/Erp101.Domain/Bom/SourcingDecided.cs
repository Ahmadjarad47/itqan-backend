using Erp101.Domain.Common;

namespace Erp101.Domain.Bom;

/// <summary>
/// Raised when a component's make-or-buy decision changes. Part 06 (procurement) handles it to open or drop
/// the component's purchase request, as the front end's SourcingUseCase does.
/// </summary>
public sealed record SourcingDecided(Guid NodeId, SourcingDecision? Previous, SourcingDecision? Current) : DomainEvent;
