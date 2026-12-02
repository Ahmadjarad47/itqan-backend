using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/12-routing-lines.md §4.</summary>
public static class OperationGroupErrors
{
    public static readonly Error NotFound = Error.NotFound("OperationGroup.NotFound", "مجموعة العمليات غير موجودة.");

    /// <summary>L10.</summary>
    public static readonly Error TooFew = Error.Validation(
        "OperationGroup.TooFew", "تحتاج المجموعة عمليتين على الأقل من مسار المكوّن نفسه.");

    /// <summary>L10.</summary>
    public static readonly Error NotConsecutive = Error.Failure(
        "OperationGroup.NotConsecutive", "العمليات المجمّعة يجب أن تكون متتالية بالمسار، بلا عملية أخرى بينها.");

    /// <summary>L10.</summary>
    public static readonly Error DifferentPlace = Error.Failure(
        "OperationGroup.DifferentPlace", "العمليات المجمّعة يجب أن تكون خارج المصنع وعند الجهة نفسها (الاسم نفسه).");

    public static readonly Error AlreadyGrouped = Error.Conflict(
        "OperationGroup.AlreadyGrouped", "إحدى العمليات في مجموعة أخرى. فكّ المجموعة أولاً.");

    /// <summary>L12.</summary>
    public static readonly Error WouldBreak = Error.Failure(
        "OperationGroup.WouldBreak", "هذا التعديل يكسر مجموعة عمليات (المكان أو الجهة أو التسلسل). فكّ المجموعة أولاً.");
}
