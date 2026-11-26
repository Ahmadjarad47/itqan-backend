using Erp101.Domain.Common;

namespace Erp101.Domain.CustomFields;

/// <summary>Rule numbers refer to docs/modules/08-custom-fields.md §4.</summary>
public static class CustomFieldErrors
{
    public static readonly Error NotFound = Error.NotFound("CustomField.NotFound", "الحقل المخصص غير موجود.");

    public static readonly Error RecordNotFound = Error.NotFound("CustomField.RecordNotFound", "السجل المطلوب غير موجود.");

    /// <summary>F1.</summary>
    public static readonly Error LabelTaken = Error.Conflict("CustomField.LabelTaken", "يوجد حقل بهذا الاسم لنفس الكيان.");

    /// <summary>F1.</summary>
    public static readonly Error InvalidLabel = Error.Validation("CustomField.InvalidLabel", "اسم الحقل مطلوب ولا يزيد عن 100 حرف.");

    /// <summary>F1.</summary>
    public static readonly Error InvalidOptions = Error.Validation(
        "CustomField.InvalidOptions", "حقول القوائم تحتاج من 1 إلى 50 خياراً غير مكرر (حتى 100 حرف للخيار)، وباقي الأنواع لا خيارات لها.");

    /// <summary>F2.</summary>
    public static readonly Error InvalidOrder = Error.Validation("CustomField.InvalidOrder", "الترتيب يجب أن يضم كل حقول الكيان مرة واحدة.");

    /// <summary>F5.</summary>
    public static Error InvalidValue(string label, string reason) => Error.Validation("CustomField.InvalidValue", $"قيمة «{label}» غير صالحة: {reason}.");

    /// <summary>F5.</summary>
    public static Error UnknownField(string key) => Error.Validation("CustomField.UnknownField", $"الحقل «{key}» غير معرَّف أو معطَّل لهذا الكيان.");

    /// <summary>F6.</summary>
    public static Error Required(IEnumerable<string> labels) => Error.Validation(
        "CustomField.Required", $"حقول إلزامية بلا قيمة: {string.Join("، ", labels)}.");

    /// <summary>§3: the caller lacks the permission of the record's kind.</summary>
    public static readonly Error Forbidden = Error.Forbidden("CustomField.Forbidden", "لا تملك صلاحية هذا الكيان.");
}
