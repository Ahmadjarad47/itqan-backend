namespace Erp101.Domain.Organization;

/// <summary>Any status may follow any other (decided for part 02, as in the front end).</summary>
public enum ProjectStatus
{
    /// <summary>قيد التخطيط. The only status in which a project may be deleted (P6).</summary>
    Planning = 0,

    /// <summary>قيد التنفيذ.</summary>
    Active = 1,

    /// <summary>متوقف مؤقتاً.</summary>
    OnHold = 2,

    /// <summary>مكتمل.</summary>
    Completed = 3,
}
