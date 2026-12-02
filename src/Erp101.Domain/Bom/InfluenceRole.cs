namespace Erp101.Domain.Bom;

/// <summary>Spec 13, C4: a component has one role only. It either drives the choice of others or is driven by them.</summary>
public enum InfluenceRole
{
    Influencer = 0,
    Affected = 1,
}
