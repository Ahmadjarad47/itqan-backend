using Erp101.Domain.Common;

namespace Erp101.Domain.Tasks;

/// <summary>Rule numbers refer to docs/modules/07-tasks.md §4.</summary>
public static class TaskErrors
{
    public static readonly Error NotFound = Error.NotFound("Task.NotFound", "المهمة غير موجودة.");

    /// <summary>§3: only the task's assignee acts on it.</summary>
    public static readonly Error NotAssignee = Error.Forbidden("Task.NotAssignee", "هذه المهمة ليست مسندة إليك.");

    /// <summary>T2.</summary>
    public static readonly Error InvalidStatus = Error.Failure(
        "Task.InvalidStatus", "لا يمكن الانتقال إلى هذه الحالة من حالة المهمة الحالية.");

    /// <summary>T6.</summary>
    public static readonly Error NotActive = Error.Failure("Task.NotActive", "يُسجَّل التقدّم فقط والمهمة نشطة.");

    public static readonly Error TooMuchProgress = Error.Failure(
        "Task.TooMuchProgress", $"لا تتجاوز قيود التقدّم {WorkTask.MaxProgressEntries} للمهمة الواحدة.");

    public static readonly Error ChatFull = Error.Failure(
        "Task.ChatFull", $"بلغت محادثة المهمة الحد الأقصى ({TaskMessage.MaxPerTask} رسالة).");

    public static readonly Error Archived = Error.Failure("Task.Archived", "المهمة مؤرشفة ولا يمكن العمل عليها.");

    /// <summary>T10.</summary>
    public static readonly Error Started = Error.Conflict("Task.Started", "استلم الموظف المهمة أو بدأ العمل فيها ولا يمكن حذفها.");

    /// <summary>T4.</summary>
    public static readonly Error ReturnNoteRequired = Error.Validation("Task.ReturnNoteRequired", "اكتب ملاحظة عند اختيار «سبب آخر».");

    /// <summary>T3.</summary>
    public static readonly Error TitleRequired = Error.Validation("Task.TitleRequired", "أدخل عنوان المهمة المخصصة.");

    public static readonly Error InvalidLinks = Error.Validation("Task.InvalidLinks", "ربط المهمة لا يطابق نوعها.");

    public static readonly Error InvalidDates = Error.Validation("Task.InvalidDates", "تاريخ النهاية قبل تاريخ البداية.");

    /// <summary>T9.</summary>
    public static readonly Error MessageInvalid = Error.Validation("Task.MessageInvalid", "نص الرسالة مطلوب ولا يزيد عن 2000 حرف.");

    public static readonly Error DepartmentNotFound = Error.Failure("Task.DepartmentNotFound", "القسم المختار غير موجود.");

    public static readonly Error AssigneeNotFound = Error.Failure("Task.AssigneeNotFound", "الموظف المختار غير موجود.");

    /// <summary>T3.</summary>
    public static readonly Error AssigneeNotInDepartment = Error.Failure("Task.AssigneeNotInDepartment", "الموظف ليس من القسم المختار.");

    public static readonly Error ProjectNotFound = Error.Failure("Task.ProjectNotFound", "المشروع المختار غير موجود.");

    public static readonly Error NodeNotFound = Error.Failure("Task.NodeNotFound", "المكوّن المختار غير موجود.");

    public static readonly Error OperationNotFound = Error.Failure("Task.OperationNotFound", "العملية المختارة غير موجودة في مسار هذا المكوّن.");

    public static readonly Error OperationCompleted = Error.Failure("Task.OperationCompleted", "العملية منجزة ولا تُسند لها مهمة جديدة.");

    public static readonly Error PurchaseNotFound = Error.Failure("Task.PurchaseNotFound", "لا يوجد طلب شراء لهذا المكوّن.");

    public static readonly Error PurchaseStageDone = Error.Failure("Task.PurchaseStageDone", "مرحلة الشراء المختارة منجزة.");
}
