namespace Erp101.Domain.Production;

/// <summary>Where an operation is carried out. Sent as text: internal, company, external.</summary>
public enum OperationLocation
{
    /// <summary>On the factory floor, on a workstation.</summary>
    Internal = 0,

    /// <summary>In another department of the company, outside the production line.</summary>
    Company = 1,

    /// <summary>At a subcontractor.</summary>
    External = 2,
}
