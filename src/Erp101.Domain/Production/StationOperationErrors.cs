using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/21-line-route-builder.md §4.</summary>
public static class StationOperationErrors
{
    public static readonly Error NotFound = Error.NotFound("StationOperation.NotFound", "عملية المحطة غير موجودة.");

    /// <summary>An operation name is unique within its station.</summary>
    public static readonly Error NameTaken = Error.Conflict("StationOperation.NameTaken", "توجد عملية بهذا الاسم في نفس المحطة.");

    public static readonly Error WorkstationNotFound = Error.Failure("StationOperation.WorkstationNotFound", "المحطة المختارة غير موجودة.");
}
