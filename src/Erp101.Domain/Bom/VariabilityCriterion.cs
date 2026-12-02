namespace Erp101.Domain.Bom;

/// <summary>Why a component is fixed or variable (spec 13). Stored as kebab-case text, e.g. <c>market-availability</c>.</summary>
public enum VariabilityCriterion
{
    MarketAvailability = 0,
    Development = 1,
    Manufacturability = 2,
    Supply = 3,
    Other = 4,
}
