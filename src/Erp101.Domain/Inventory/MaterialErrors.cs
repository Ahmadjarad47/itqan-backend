using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>Rule numbers refer to docs/modules/05-warehouses.md §4.</summary>
public static class MaterialErrors
{
    public static readonly Error NotFound = Error.NotFound("Material.NotFound", "بطاقة المنتج غير موجودة.");

    /// <summary>M1.</summary>
    public static readonly Error CodeTaken = Error.Conflict("Material.CodeTaken", "توجد بطاقة منتج بهذا الرمز.");

    /// <summary>M5.</summary>
    public static readonly Error HasMovements = Error.Conflict(
        "Material.HasMovements", "لا يمكن حذف بطاقة لها حركات مخزون. البطاقة تبقى للسجل.");

    public static readonly Error CategoryNotFound = Error.Failure("Material.CategoryNotFound", "الفئة المختارة غير موجودة في قائمة الفئات.");

    public static readonly Error NatureNotFound = Error.Failure("Material.NatureNotFound", "التصنيف المختار غير موجود في قائمة التصنيفات.");

    public static readonly Error LocationNotFound = Error.NotFound("Material.LocationNotFound", "هذا المكان غير معيّن لهذه البطاقة.");

    public static readonly Error LocationNotEmpty = Error.Conflict("Material.LocationNotEmpty", "لا يمكن إزالة مكان فيه رصيد.");
}
