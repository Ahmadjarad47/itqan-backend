using Erp101.Domain.Common;

namespace Erp101.Domain.People;

public static class DepartmentErrors
{
    public static readonly Error NotFound = Error.NotFound("Department.NotFound", "القسم غير موجود.");

    /// <summary>R7.</summary>
    public static readonly Error NameTaken = Error.Conflict("Department.NameTaken", "يوجد قسم بهذا الاسم.");

    /// <summary>R8.</summary>
    public static Error HasEmployees(int count) => Error.Conflict(
        "Department.HasEmployees",
        $"لا يمكن حذف القسم: يوجد فيه {count} موظف. انقلهم إلى قسم آخر أولاً.");

    /// <summary>Spec 04: workstations and in-company operations point at their department.</summary>
    public static Error HasProduction(int workstations, int operations) => Error.Conflict(
        "Department.HasProduction",
        $"لا يمكن حذف القسم: تتبعه {workstations} محطة عمل و{operations} عملية تصنيع. انقلها إلى قسم آخر أولاً.");

    /// <summary>Spec 07: tasks are sent to a department.</summary>
    public static Error HasTasks(int count) => Error.Conflict(
        "Department.HasTasks",
        $"لا يمكن حذف القسم: أُسندت إليه {count} مهمة. احذفها أو أعد إسنادها أولاً.");
}
