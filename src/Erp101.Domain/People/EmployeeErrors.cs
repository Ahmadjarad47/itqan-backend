using Erp101.Domain.Common;

namespace Erp101.Domain.People;

public static class EmployeeErrors
{
    public static readonly Error NotFound = Error.NotFound("Employee.NotFound", "الموظف غير موجود.");

    /// <summary>R4.</summary>
    public static readonly Error LastActiveAdministrator = Error.Failure(
        "Employee.LastActiveAdministrator", "يجب أن يبقى مدير نظام واحد نشط على الأقل.");

    /// <summary>R5.</summary>
    public static readonly Error CannotDeactivateSelf = Error.Failure(
        "Employee.CannotDeactivateSelf", "لا يمكنك تعطيل حسابك الحالي.");

    public static readonly Error CannotResetOwnPassword = Error.Failure(
        "Employee.CannotResetOwnPassword", "غيّر كلمة سرك من صفحة تغيير كلمة السر.");

    /// <summary>R6.</summary>
    public static readonly Error EmailTaken = Error.Conflict("Employee.EmailTaken", "هذا البريد مستخدم لموظف آخر.");

    public static readonly Error DepartmentNotFound = Error.Validation("Employee.DepartmentNotFound", "القسم المختار غير موجود.");

    public static readonly Error RoleNotFound = Error.Validation("Employee.RoleNotFound", "الدور المختار غير موجود.");
}
