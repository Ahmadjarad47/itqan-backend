using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>Rule numbers refer to docs/modules/05-warehouses.md §4.</summary>
public static class StockErrors
{
    /// <summary>S2.</summary>
    public static Error Insufficient(decimal available) => Error.Failure(
        "Stock.Insufficient", $"الرصيد غير كافٍ: المتاح {available:0.####} فقط.");

    /// <summary>S3.</summary>
    public static readonly Error InvalidLocation = Error.Failure(
        "Stock.InvalidLocation", "المستودع غير موجود، أو الرف لا يتبع هذا المستودع.");

    public static readonly Error SameLocation = Error.Failure("Stock.SameLocation", "مكان المصدر والوجهة متطابقان.");

    /// <summary>S5.</summary>
    public static readonly Error NoDifference = Error.Failure("Stock.NoDifference", "الكمية المعدودة تساوي الرصيد الحالي، لا يوجد ما يُسوّى.");
}
