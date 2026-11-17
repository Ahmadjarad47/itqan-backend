using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>Rule numbers refer to docs/modules/02-programs-projects.md §4.</summary>
public static class ProgramErrors
{
    public static readonly Error NotFound = Error.NotFound("Program.NotFound", "البرنامج غير موجود.");

    /// <summary>P1.</summary>
    public static readonly Error CodeTaken = Error.Conflict("Program.CodeTaken", "يوجد برنامج بهذا الرمز.");

    /// <summary>P4.</summary>
    public static Error HasProjects(int count) => Error.Conflict(
        "Program.HasProjects",
        $"لا يمكن حذف البرنامج: يوجد تحته {count} مشروع. انقلها إلى برنامج آخر أولاً.");
}
