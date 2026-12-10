using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>Rule numbers refer to docs/modules/17-file-types.md §4.</summary>
public static class FileTypeErrors
{
    /// <summary>F1.</summary>
    public static Error InvalidExtension(string value) => Error.Validation(
        "FileType.InvalidExtension", $"الامتداد \"{value}\" غير صالح. يُسمح بحروف إنجليزية وأرقام فقط (حتى 15 خانة).");

    /// <summary>F2.</summary>
    public static readonly Error Empty = Error.Validation("FileType.Empty", "يجب إدخال امتداد واحد على الأقل.");

    /// <summary>F2.</summary>
    public static readonly Error TooMany = Error.Validation("FileType.TooMany", $"الحد الأقصى {FileTypeRule.MaxExtensions} امتداداً لكل نوع.");

    public static readonly Error NotFound = Error.NotFound("FileType.NotFound", "نوع الملف غير موجود أو لا يمكن تعديل امتداداته.");
}
