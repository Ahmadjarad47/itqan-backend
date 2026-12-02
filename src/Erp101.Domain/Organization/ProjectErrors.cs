using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>Rule numbers refer to docs/modules/02-programs-projects.md §4.</summary>
public static class ProjectErrors
{
    public static readonly Error NotFound = Error.NotFound("Project.NotFound", "المشروع غير موجود.");

    /// <summary>P2.</summary>
    public static readonly Error CodeTaken = Error.Conflict("Project.CodeTaken", "يوجد مشروع بهذا الرمز.");

    /// <summary>P6.</summary>
    public static readonly Error NotDeletable = Error.Failure(
        "Project.NotDeletable", "لا يمكن حذف مشروع بعد بدء تنفيذه. يُحذف المشروع فقط وهو قيد التخطيط.");

    /// <summary>Spec 13, C27.</summary>
    public static readonly Error HasOrders = Error.Conflict("Project.HasOrders", "لا يمكن حذف المشروع: عليه أوامر إنتاج غير ملغاة.");

    public static readonly Error ProgramNotFound = Error.Validation("Project.ProgramNotFound", "البرنامج المختار غير موجود.");
}
