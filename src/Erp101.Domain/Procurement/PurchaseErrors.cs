using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>Rule numbers refer to docs/modules/06-procurement.md §4.</summary>
public static class PurchaseErrors
{
    public static readonly Error NotFound = Error.NotFound("Purchase.NotFound", "طلب الشراء غير موجود.");

    public static readonly Error ContactNotFound = Error.NotFound("Purchase.ContactNotFound", "سجل التواصل غير موجود في هذا الطلب.");

    public static readonly Error QuoteNotFound = Error.NotFound("Purchase.QuoteNotFound", "عرض السعر غير موجود في هذا الطلب.");

    public static readonly Error TooManyEntries = Error.Failure(
        "Purchase.TooManyEntries", $"لا تتجاوز سجلات التواصل أو العروض {PurchaseRequest.MaxEntries} في الطلب الواحد.");

    /// <summary>R3.</summary>
    public static readonly Error StageOrder = Error.Failure(
        "Purchase.StageOrder", "تُنجز المراحل بالترتيب، ولا يُتراجع عن مرحلة قبل إلغاء المراحل اللاحقة لها.");

    /// <summary>R4: the reason says what is missing.</summary>
    public static Error StageBlocked(string reason) => Error.Failure("Purchase.StageBlocked", reason);

    /// <summary>R10.</summary>
    public static readonly Error Received = Error.Failure(
        "Purchase.Received", "تم استلام الطلب في المستودع وتحرّك المخزون، ولا يمكن تغييره. صحّح بحركة مخزون (إرجاع أو تعديل).");

    /// <summary>R11.</summary>
    public static readonly Error Started = Error.Conflict("Purchase.Started", "بدأت مراحل هذا الطلب ولا يمكن حذفه.");

    /// <summary>R14.</summary>
    public static readonly Error CorrectiveActionRequired = Error.Validation(
        "Purchase.CorrectiveActionRequired", "عند رفض الجودة اكتب الإجراء التصحيحي.");

    /// <summary>R8.</summary>
    public static Error McdmInvalid(string reason) => Error.Validation("Purchase.McdmInvalid", reason);

    public static readonly Error SupplierNotFound = Error.Failure("Purchase.SupplierNotFound", "المورد المختار غير موجود.");

    public static readonly Error WarehouseNotFound = Error.Failure("Purchase.WarehouseNotFound", "المستودع المختار غير موجود.");

    public static readonly Error MaterialNotFound = Error.Failure("Purchase.MaterialNotFound", "بطاقة المنتج المختارة غير موجودة.");

    /// <summary>R9: the component's code already belongs to a card that is not a purchased part.</summary>
    public static readonly Error CardCodeTaken = Error.Conflict(
        "Purchase.CardCodeTaken", "رمز المكوّن مستخدم في بطاقة منتج ليست من نوع «قطعة مشتراة»، لا يمكن فتح بطاقة الاستلام.");
}
