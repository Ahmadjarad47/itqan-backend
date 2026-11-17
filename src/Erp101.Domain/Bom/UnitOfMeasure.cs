namespace Erp101.Domain.Bom;

/// <summary>Unit a quantity is counted in. Sent as text: pcs, kg, m, m2, l, set, pack (as the front end).</summary>
public enum UnitOfMeasure
{
    Pcs = 0,
    Kg = 1,
    M = 2,
    M2 = 3,
    L = 4,
    Set = 5,
    Pack = 6,
}
