namespace Erp101.Domain.Procurement;

/// <summary>Derived from what the request is linked to: a component, a warehouse card, or neither.</summary>
public enum PurchaseKind
{
    Component = 0,
    Standalone = 1,
    Supply = 2,
}
