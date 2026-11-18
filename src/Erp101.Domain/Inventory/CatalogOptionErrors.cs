using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

public static class CatalogOptionErrors
{
    public static readonly Error NotFound = Error.NotFound("CatalogOption.NotFound", "الخيار غير موجود.");

    public static readonly Error CodeTaken = Error.Conflict("CatalogOption.CodeTaken", "يوجد في هذه القائمة خيار بهذا الرمز.");

    /// <summary>W6.</summary>
    public static Error InUse(int materials) => Error.Conflict(
        "CatalogOption.InUse", $"لا يمكن حذف الخيار: مستخدم في {materials} بطاقة منتج.");
}
