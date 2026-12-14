namespace Erp101.Domain.Bom;

/// <summary>
/// Make, buy or assemble. A component without a decision yet has <c>null</c>.
/// Make and assemble are both done in house: the component goes to the production pool and has a route of operations
/// (assembly is putting its children together); buy sends it to procurement.
/// </summary>
public enum SourcingDecision
{
    Make = 0,
    Buy = 1,
    Assemble = 2,
}
