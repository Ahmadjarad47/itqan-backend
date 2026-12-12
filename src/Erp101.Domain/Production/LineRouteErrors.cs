using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rule numbers refer to docs/modules/21-line-route-builder.md §4.</summary>
public static class LineRouteErrors
{
    /// <summary>S8.</summary>
    public static readonly Error Empty = Error.Failure("LineRoute.Empty", "اختر محطة واحدة على الأقل من الخط.");

    /// <summary>S9.</summary>
    public static readonly Error StationNotInLine = Error.Failure("LineRoute.StationNotInLine", "إحدى المحطات المختارة ليست على هذا الخط.");

    /// <summary>S10.</summary>
    public static readonly Error OperationNotInStation = Error.Failure("LineRoute.OperationNotInStation", "إحدى العمليات المختارة ليست من عمليات محطتها.");
}
