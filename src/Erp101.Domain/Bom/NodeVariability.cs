namespace Erp101.Domain.Bom;

/// <summary>Spec 13: a component is either fixed (one design) or variable (it has versions). A component not classified yet has <c>null</c>.</summary>
public enum NodeVariability
{
    Fixed = 0,
    Variable = 1,
}
