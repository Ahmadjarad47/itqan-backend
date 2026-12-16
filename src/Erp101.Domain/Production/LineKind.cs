namespace Erp101.Domain.Production;

/// <summary>Who runs a production line. Sent and stored as text: internal, external.</summary>
public enum LineKind
{
    /// <summary>A line inside the company's own factory.</summary>
    Internal = 0,

    /// <summary>An outside contractor (مقاول خارجي): its stations are the contractor's own and its operations are done at a subcontractor.</summary>
    External = 1,
}
