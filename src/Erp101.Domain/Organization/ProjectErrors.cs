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

    /// <summary>Spec 19, T2: only a template can be copied.</summary>
    public static readonly Error NotTemplate = Error.Validation(
        "Project.NotTemplate", "لا يمكن إرسال نسخة إنتاج للإنتاج مرة ثانية. أرسل القالب الأصلي.");

    /// <summary>Spec 19, T3.</summary>
    public static Error InvalidCode(string reason) => Error.Validation("Project.InvalidCode", reason);

    /// <summary>Spec 19, T8.</summary>
    public static Error CopyTooLarge(string reason) => Error.Validation("Project.CopyTooLarge", reason);

    /// <summary>Spec 19, T9.</summary>
    public static readonly Error ContractOnTemplate = Error.Validation(
        "Contract.TemplateProject", "العقود بتنوقّع على نسخ الإنتاج فقط. أرسل القالب للإنتاج ووقّع العقد على النسخة.");
}
