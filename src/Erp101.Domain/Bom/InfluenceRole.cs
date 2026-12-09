namespace Erp101.Domain.Bom;

/// <summary>
/// Spec 13, C4: whether a component drives the choice of others, is driven by them, or both at once (the camera is affected by the
/// sensor and drives the mount).
/// </summary>
public enum InfluenceRole
{
    Influencer = 0,
    Affected = 1,
    Both = 2,
}
