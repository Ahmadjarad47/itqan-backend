using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/12-routing-lines.md §4.</summary>
public static class LineErrors
{
    public static readonly Error NotFound = Error.NotFound("Line.NotFound", "خط الإنتاج غير موجود.");

    /// <summary>L1.</summary>
    public static readonly Error CodeTaken = Error.Conflict("Line.CodeTaken", "يوجد خط إنتاج بهذا الرمز.");

    /// <summary>Line names are unique (case and surrounding spaces ignored).</summary>
    public static readonly Error NameTaken = Error.Conflict("Line.NameTaken", "يوجد خط إنتاج بهذا الاسم.");

    /// <summary>L1: a line with stations stays.</summary>
    public static Error InUse(int stations) => Error.Conflict(
        "Line.InUse", $"لا يمكن حذف الخط لأن فيه {stations} محطة. انقل المحطات إلى خط آخر أو أخرجها من الخطوط أولاً.");
}
