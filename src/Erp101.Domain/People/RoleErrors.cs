using Erp101.Domain.Common;

namespace Erp101.Domain.People;

public static class RoleErrors
{
    public static readonly Error NotFound = Error.NotFound("Role.NotFound", "الدور غير موجود.");

    /// <summary>R7.</summary>
    public static readonly Error NameTaken = Error.Conflict("Role.NameTaken", "يوجد دور بهذا الاسم.");

    /// <summary>R1.</summary>
    public static readonly Error AdministratorPermissionsFixed = Error.Failure(
        "Role.AdministratorPermissionsFixed", "صلاحيات دور مدير النظام ثابتة ولا يمكن تعديلها.");

    /// <summary>R2.</summary>
    public static readonly Error SystemRoleCannotBeDeleted = Error.Failure(
        "Role.SystemRoleCannotBeDeleted", "الأدوار المدمجة في النظام لا تُحذف.");

    /// <summary>R3.</summary>
    public static Error HasEmployees(int count) => Error.Conflict(
        "Role.HasEmployees",
        $"لا يمكن حذف الدور: يوجد {count} مستخدم مرتبط به. انقلهم إلى دور آخر أولاً.");

    public static Error UnknownPermissions(IEnumerable<string> keys) => Error.Validation(
        "Role.UnknownPermissions", $"صلاحيات غير معروفة: {string.Join("، ", keys)}");
}
