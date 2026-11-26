using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>Rule numbers refer to docs/modules/06-procurement.md §4.</summary>
public static class SupplierErrors
{
    public static readonly Error NotFound = Error.NotFound("Supplier.NotFound", "المورد غير موجود.");

    public static readonly Error NameTaken = Error.Conflict("Supplier.NameTaken", "يوجد مورد بهذا الاسم.");

    /// <summary>R13.</summary>
    public static readonly Error InUse = Error.Conflict("Supplier.InUse", "المورد مستخدم في طلبات شراء ولا يمكن حذفه.");
}
