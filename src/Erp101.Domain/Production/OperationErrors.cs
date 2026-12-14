using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/04-production.md §4.</summary>
public static class OperationErrors
{
    public static readonly Error NotFound = Error.NotFound("Operation.NotFound", "العملية غير موجودة.");

    /// <summary>R1.</summary>
    public static readonly Error NotMakeComponent = Error.Failure(
        "Operation.NotMakeComponent", "مسار الإنتاج للمكونات التي قرارها «تصنيع» أو «تجميع» فقط. غيّر قرار التوريد أولاً.");

    /// <summary>R2.</summary>
    public static readonly Error SequenceTaken = Error.Conflict("Operation.SequenceTaken", "يوجد في مسار هذا المكوّن عملية بهذا الرقم.");

    /// <summary>R3.</summary>
    public static readonly Error InvalidWindow = Error.Validation("Operation.InvalidWindow", "أبكر بداية يجب ألا تكون بعد آخر موعد للإنهاء.");

    /// <summary>R5.</summary>
    public static readonly Error WorkstationNotFound = Error.Failure("Operation.WorkstationNotFound", "محطة العمل المختارة غير موجودة.");

    /// <summary>R5.</summary>
    public static readonly Error DepartmentNotFound = Error.Failure("Operation.DepartmentNotFound", "القسم المنفّذ المختار غير موجود.");

    /// <summary>Spec 12, L7b.</summary>
    public static readonly Error LumpCostRequired = Error.Validation(
        "Operation.LumpCostRequired", "اكتب المبلغ المقطوع للقطعة (lumpUnitCost) عند اختيار «مبلغ مقطوع».");

    /// <summary>R9.</summary>
    public static readonly Error InvalidReworkTarget = Error.Failure(
        "Operation.InvalidReworkTarget", "عملية الرجوع يجب أن تكون عملية موجودة في نفس المسار، برقم لا يتجاوز رقم هذه العملية.");

    /// <summary>Spec 05b, P2.</summary>
    public static readonly Error InvalidConsumable = Error.Failure(
        "Operation.InvalidConsumable", "المستهلك يجب أن يكون بطاقة من نوع «مواد مستهلكة»، ومرة واحدة في العملية.");

    /// <summary>R10.</summary>
    public static readonly Error InvalidInput = Error.Failure(
        "Operation.InvalidInput",
        "مُدخل غير صالح: المكوّن يجب أن يكون تحت مكوّن العملية في الشجرة، والعملية يجب أن تسبقها في نفس المسار أو تكون من مسار مكوّن ابن مباشر.");
}
