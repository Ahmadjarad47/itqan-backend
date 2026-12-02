using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>Rule numbers refer to docs/modules/02-programs-projects.md §4.</summary>
public static class ProjectModelErrors
{
    public static readonly Error NotFound = Error.NotFound("ProjectModel.NotFound", "الموديل غير موجود.");

    /// <summary>P7.</summary>
    public static readonly Error CodeTaken = Error.Conflict("ProjectModel.CodeTaken", "يوجد موديل بهذا الرمز.");

    /// <summary>P8.</summary>
    public static readonly Error InvalidUnitCount = Error.Validation(
        "ProjectModel.InvalidUnitCount", $"عدد الوحدات يجب أن يكون من 1 إلى {ProjectModel.MaxUnitsPerBatch}.");

    /// <summary>Spec 13.</summary>
    public static readonly Error HasOrders = Error.Conflict(
        "ProjectModel.HasOrders", "لا يمكن حذف الموديل: عليه أوامر إنتاج.");

    public static readonly Error UnitNotFound = Error.NotFound("ProjectModel.UnitNotFound", "الوحدة غير موجودة في هذا الموديل.");

    /// <summary>P9: a generated serial already exists (another model produced the same prefix).</summary>
    public static readonly Error SerialTaken = Error.Conflict(
        "ProjectModel.SerialTaken", "أحد الأرقام التسلسلية الجديدة مستخدم مسبقاً. غيّر رمز الموديل أو راجع الوحدات.");
}
