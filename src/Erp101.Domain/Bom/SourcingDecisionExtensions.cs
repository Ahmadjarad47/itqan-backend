namespace Erp101.Domain.Bom;

public static class SourcingDecisionExtensions
{
    /// <summary>Made or assembled in house: it has a production route and appears in the production pool.</summary>
    public static bool IsInHouse(this SourcingDecision? decision) => decision is SourcingDecision.Make or SourcingDecision.Assemble;
}
