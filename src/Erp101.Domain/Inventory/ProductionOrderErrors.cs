using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>Rule numbers refer to docs/modules/13-bom-configurations.md §4.</summary>
public static class ProductionOrderErrors
{
    public static readonly Error NotFound = Error.NotFound("ProductionOrder.NotFound", "أمر الإنتاج غير موجود.");

    /// <summary>C25, C26.</summary>
    public static readonly Error InvalidStatus = Error.Conflict(
        "ProductionOrder.InvalidStatus", "حالة أمر الإنتاج لا تسمح بهذه العملية.");

    /// <summary>C24: the card is not one of the order's reservations.</summary>
    public static readonly Error NoReservation = Error.Failure(
        "ProductionOrder.NoReservation", "هذه البطاقة غير مطلوبة بأمر الإنتاج المختار.");

    /// <summary>C20: <paramref name="shortages"/> says what is missing.</summary>
    public static Error ShortageNotAcknowledged(string shortages) => Error.Failure(
        "Production.ShortageNotAcknowledged", $"في نقص بالمواد المحجوزة: {shortages}. أكّد الانتقال للإنتاج رغم النقص.");

    /// <summary>C12.</summary>
    public static readonly Error ConfigurationIncomplete = Error.Failure(
        "Production.ConfigurationIncomplete", "تهيئة المنتج غير مكتملة: اختر إصداراً لكل مكوّن متغير.");

    /// <summary>C12.</summary>
    public static Error Incompatible(string reason) => Error.Failure(
        "Production.Incompatible", $"اختيار الإصدارات غير متوافق: {reason}");
}
