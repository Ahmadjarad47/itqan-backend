using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>Rule numbers refer to docs/modules/05-warehouses.md §4.</summary>
public static class StockErrors
{
    /// <summary>S2.</summary>
    public static Error Insufficient(decimal available) => Error.Failure(
        "Stock.Insufficient", $"الرصيد غير كافٍ: المتاح {available:0.####} فقط.");

    /// <summary>S2 for a named card (requisition issues, operation consumables).</summary>
    public static Error InsufficientFor(string material, decimal available, decimal needed) => Error.Failure(
        "Stock.Insufficient", $"رصيد «{material}» غير كافٍ: المطلوب {needed:0.####} والمتاح {available:0.####}.");

    /// <summary>S3.</summary>
    public static readonly Error InvalidLocation = Error.Failure(
        "Stock.InvalidLocation", "المستودع غير موجود، أو الرف لا يتبع هذا المستودع.");

    public static readonly Error SameLocation = Error.Failure("Stock.SameLocation", "مكان المصدر والوجهة متطابقان.");

    /// <summary>S5.</summary>
    public static readonly Error NoDifference = Error.Failure("Stock.NoDifference", "الكمية المعدودة تساوي الرصيد الحالي، لا يوجد ما يُسوّى.");
}
