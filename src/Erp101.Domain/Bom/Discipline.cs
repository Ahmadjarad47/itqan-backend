namespace Erp101.Domain.Bom;

/// <summary>Engineering discipline of a component. Sent as kebab-case text (mechanical, electrical…).</summary>
public enum Discipline
{
    Mechanical = 0,
    Electrical = 1,
    Electronic = 2,
    Pneumatic = 3,
    Hydraulic = 4,
    Software = 5,
    Other = 6,
}
