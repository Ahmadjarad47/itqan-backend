using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>Rule numbers refer to docs/modules/05b-warehouses.md §4.</summary>
public static class RequisitionErrors
{
    public static readonly Error NotFound = Error.NotFound("Requisition.NotFound", "طلب الاحتياج غير موجود.");

    /// <summary>Q1.</summary>
    public static readonly Error NumberTaken = Error.Conflict("Requisition.NumberTaken", "يوجد طلب احتياج بهذا الرقم.");

    /// <summary>Q3.</summary>
    public static readonly Error InvalidStatus = Error.Failure(
        "Requisition.InvalidStatus", "لا يمكن الانتقال إلى هذه الحالة. «تم التسليم» يكون بصرف الطلب فقط، والتنقل خطوة واحدة بين جديد وجاري التجهيز وجاهز.");

    /// <summary>Q4.</summary>
    public static readonly Error Closed = Error.Failure("Requisition.Closed", "الطلب مسلَّم أو ملغى ولا يمكن تغييره.");

    /// <summary>Q5.</summary>
    public static readonly Error NotEditable = Error.Failure("Requisition.NotEditable", "يُعدَّل الطلب فقط وهو جديد أو جاري التجهيز.");

    public static readonly Error LineNotFound = Error.Failure("Requisition.LineNotFound", "أحد أسطر الصرف لا يتبع هذا الطلب.");

    /// <summary>Q6.</summary>
    public static readonly Error OverRequested = Error.Failure("Requisition.OverRequested", "كمية الصرف لا يمكن أن تتجاوز الكمية المطلوبة في السطر.");

    public static readonly Error DepartmentNotFound = Error.Failure("Requisition.DepartmentNotFound", "القسم الطالب غير موجود.");

    public static readonly Error ProjectNotFound = Error.Failure("Requisition.ProjectNotFound", "المشروع المختار غير موجود.");

    public static readonly Error WarehouseNotFound = Error.Failure("Requisition.WarehouseNotFound", "المستودع المختار غير موجود.");

    public static readonly Error MaterialNotFound = Error.Failure("Requisition.MaterialNotFound", "إحدى البطاقات في الأسطر غير موجودة.");
}
