namespace Erp101.Domain.Organization;

/// <summary>Any status may follow any other (P11, as in the front end).</summary>
public enum SerialUnitStatus
{
    /// <summary>مخططة.</summary>
    Planned = 0,

    /// <summary>قيد التصنيع.</summary>
    InProduction = 1,

    /// <summary>قيد الاختبار.</summary>
    Testing = 2,

    /// <summary>مُسلّمة.</summary>
    Delivered = 3,
}
