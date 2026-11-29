using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>Rule numbers refer to docs/modules/05-warehouses.md §4.</summary>
public static class WarehouseErrors
{
    public static readonly Error NotFound = Error.NotFound("Warehouse.NotFound", "المستودع غير موجود.");

    /// <summary>W1.</summary>
    public static readonly Error CodeTaken = Error.Conflict("Warehouse.CodeTaken", "يوجد مستودع بهذا الرمز.");

    /// <summary>W2.</summary>
    public static readonly Error CircularParent = Error.Failure(
        "Warehouse.CircularParent", "لا يمكن أن يكون المستودع تابعاً لنفسه أو لأحد مستودعاته الفرعية.");

    public static readonly Error ParentNotFound = Error.Failure("Warehouse.ParentNotFound", "المستودع الأب المختار غير موجود.");

    public static readonly Error ManagerNotFound = Error.Failure("Warehouse.ManagerNotFound", "أمين المستودع المختار غير موجود.");

    /// <summary>W3.</summary>
    public static readonly Error HasStock = Error.Conflict(
        "Warehouse.HasStock", "لا يمكن حذف المستودع: فيه رصيد أو سجل حركات. انقل الرصيد أولاً، والمستودع الذي له حركات يبقى للسجل.");

    public static readonly Error AwaitedByPurchase = Error.Conflict(
        "Warehouse.AwaitedByPurchase", "لا يمكن حذف المستودع: طلب شراء لم يُستلم بعد سيُستلم فيه.");

    /// <summary>W1.</summary>
    public static readonly Error ShelfCodeTaken = Error.Conflict("Shelf.CodeTaken", "يوجد في هذا المستودع رف بهذا الرمز.");

    public static readonly Error ShelfNotFound = Error.NotFound("Shelf.NotFound", "الرف غير موجود في هذا المستودع.");

    /// <summary>W4.</summary>
    public static readonly Error ShelfHasStock = Error.Conflict(
        "Shelf.HasStock", "لا يمكن حذف رف عليه رصيد أو له سجل حركات. انقل الرصيد أولاً، والرف الذي له حركات يبقى للسجل.");

    public static readonly Error TooManyShelves = Error.Failure(
        "Shelf.TooMany", $"لا يتجاوز المستودع {Warehouse.MaxShelves} رف.");

    public static readonly Error ShelfPrefixTooLong = Error.Validation("Shelf.PrefixTooLong", "البادئة أطول من المسموح لرموز الرفوف.");

    public static readonly Error TooDeep = Error.Failure(
        "Warehouse.TooDeep", $"لا تتجاوز تفرعات المستودعات {Warehouse.MaxDepth} مستويات.");

    /// <summary>W5.</summary>
    public static readonly Error InvalidShelfCount = Error.Validation(
        "Shelf.InvalidCount", $"عدد الرفوف يجب أن يكون من 1 إلى {Warehouse.MaxShelvesPerBatch}.");
}
