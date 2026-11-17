using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/04-production.md §4.</summary>
public static class WorkstationErrors
{
    public static readonly Error NotFound = Error.NotFound("Workstation.NotFound", "محطة العمل غير موجودة.");

    /// <summary>R13.</summary>
    public static readonly Error CodeTaken = Error.Conflict("Workstation.CodeTaken", "توجد محطة عمل بهذا الرمز.");

    public static readonly Error DepartmentNotFound = Error.Failure("Workstation.DepartmentNotFound", "القسم المختار غير موجود.");

    /// <summary>R13: a station used by operations stays.</summary>
    public static Error InUse(int operations) => Error.Conflict(
        "Workstation.InUse", $"لا يمكن حذف محطة العمل لأنها مستخدمة في {operations} عملية. انقل العمليات إلى محطة أخرى أولاً.");
}
