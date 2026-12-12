using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/21-line-route-builder.md §4.</summary>
public static class StationOperationErrors
{
    public static readonly Error NotFound = Error.NotFound("StationOperation.NotFound", "عملية المحطة غير موجودة.");

    public static readonly Error WorkstationNotFound = Error.Failure("StationOperation.WorkstationNotFound", "المحطة المختارة غير موجودة.");
}
