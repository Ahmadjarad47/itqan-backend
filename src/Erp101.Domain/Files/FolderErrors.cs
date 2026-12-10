using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>Rule numbers refer to docs/modules/18-component-folders.md §4.</summary>
public static class FolderErrors
{
    public static readonly Error NotFound = Error.NotFound("Folder.NotFound", "المجلد غير موجود.");

    /// <summary>D1.</summary>
    public static readonly Error InvalidName = Error.Validation(
        "Folder.InvalidName", $"اسم المجلد مطلوب (حتى {FolderRules.NameMaxLength} حرفاً) ولا يحتوي على / \\ : * ? \" < > | أو رموز تحكم.");

    /// <summary>D1.</summary>
    public static readonly Error TooDeep = Error.Validation("Folder.TooDeep", $"أقصى عمق للمجلدات {FolderRules.MaxDepth} مستويات.");

    /// <summary>D1.</summary>
    public static readonly Error NameTaken = Error.Conflict("Folder.NameTaken", "يوجد مجلد بهذا الاسم في نفس المكان.");

    /// <summary>D3.</summary>
    public static readonly Error Cycle = Error.Conflict("Folder.Cycle", "لا يمكن نقل المجلد إلى نفسه أو إلى أحد مجلداته الفرعية.");

    /// <summary>D1.</summary>
    public static readonly Error TooMany = Error.Conflict("Folder.TooMany", $"بلغ هذا المكوّن الحد الأقصى من المجلدات ({FolderRules.MaxPerOwner}).");

    /// <summary>D3: a file or folder only moves inside its own component.</summary>
    public static readonly Error WrongOwner = Error.Validation("Folder.WrongOwner", "المجلد يتبع مكوّناً آخر.");

    /// <summary>Folders exist for components only.</summary>
    public static readonly Error OwnerNotSupported = Error.Validation("Folder.OwnerNotSupported", "المجلدات للمكوّنات فقط.");

    /// <summary>D10: the summary asks for at most <see cref="FolderRules.MaxSummaryIds"/> components at once.</summary>
    public static readonly Error SummaryTooMany = Error.Validation("Folder.SummaryTooMany", $"الحد الأقصى {FolderRules.MaxSummaryIds} مكوّن في الطلب الواحد.");

    /// <summary>D10.</summary>
    public static readonly Error SummaryIdsRequired = Error.Validation("Folder.SummaryIdsRequired", "حدّد مكوّناً واحداً على الأقل.");
}
