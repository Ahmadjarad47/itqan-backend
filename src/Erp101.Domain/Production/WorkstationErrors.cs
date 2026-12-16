using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/04-production.md §4.</summary>
public static class WorkstationErrors
{
    public static readonly Error NotFound = Error.NotFound("Workstation.NotFound", "محطة العمل غير موجودة.");

    /// <summary>R13.</summary>
    public static readonly Error CodeTaken = Error.Conflict("Workstation.CodeTaken", "توجد محطة عمل بهذا الرمز.");

    /// <summary>A station name is unique within its line (stations under no line count as one group).</summary>
    public static readonly Error NameTaken = Error.Conflict("Workstation.NameTaken", "توجد محطة عمل بهذا الاسم في نفس الخط.");

    public static readonly Error LineNotFound = Error.Failure("Workstation.LineNotFound", "خط الإنتاج المختار غير موجود.");

    /// <summary>L3.</summary>
    public static readonly Error RateDateTaken = Error.Conflict("Workstation.RateDateTaken", "للمحطة سعر مسجّل بهذا التاريخ.");

    /// <summary>L3.</summary>
    public static readonly Error RateLocked = Error.Failure(
        "Workstation.RateLocked", "هذا السعر ساري ولا يُحذف. أضف سعراً جديداً بتاريخ لاحق.");

    public static readonly Error RateNotFound = Error.NotFound("Workstation.RateNotFound", "السعر غير موجود لهذه المحطة.");

    public static readonly Error DepartmentNotFound = Error.Failure("Workstation.DepartmentNotFound", "القسم المختار غير موجود.");

    /// <summary>R13: a station used by operations stays.</summary>
    public static Error InUse(int operations) => Error.Conflict(
        "Workstation.InUse", $"لا يمكن حذف محطة العمل لأنها مستخدمة في {operations} عملية. انقل العمليات إلى محطة أخرى أولاً.");

    /// <summary>Spec 21, S13: a station with operations of its own (tab «عمليات المحطات») stays.</summary>
    public static Error HasStationOperations(int operations) => Error.Conflict(
        "Workstation.HasStationOperations",
        $"لا يمكن حذف محطة العمل لأن لها {operations} عملية في «عمليات المحطات». احذف عملياتها أو انقلها إلى محطة أخرى أولاً.");
}
