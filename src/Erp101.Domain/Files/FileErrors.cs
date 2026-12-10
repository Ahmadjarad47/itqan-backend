using Erp101.Domain.Common;

namespace Erp101.Domain.Files;

/// <summary>Rule numbers refer to docs/modules/09-files-live.md §4.</summary>
public static class FileErrors
{
    public static readonly Error NotFound = Error.NotFound("File.NotFound", "الملف غير موجود.");

    /// <summary>A3.</summary>
    public static readonly Error OwnerNotFound = Error.NotFound("File.OwnerNotFound", "السجل المرفق به الملف غير موجود.");

    /// <summary>A1.</summary>
    public static Error ExtensionNotAllowed(AttachmentKind kind, IEnumerable<string> allowed) => Error.Validation(
        "File.ExtensionNotAllowed", $"امتداد الملف غير مسموح لهذا النوع. المسموح: {string.Join("، ", allowed)}.");

    /// <summary>D5: no kind's list holds the extension.</summary>
    public static Error ExtensionNotAllowedAnywhere(IEnumerable<string> allowed) => Error.Validation(
        "File.ExtensionNotAllowed", $"امتداد الملف غير مسموح. المسموح: {string.Join("، ", allowed)}.");

    /// <summary>A1: kinds other than document belong to components.</summary>
    public static readonly Error KindNotAllowed = Error.Validation("File.KindNotAllowed", "هذا النوع من الملفات للمكوّنات فقط.");

    /// <summary>Spec 10, I1: a picture must be png, jpeg or webp.</summary>
    public static readonly Error ContentTypeNotAllowed = Error.Validation("File.ContentTypeNotAllowed", "نوع محتوى الصورة غير مسموح. المسموح: png، jpeg، webp.");

    /// <summary>The bytes are not a png, jpeg or webp picture, whatever the upload claims.</summary>
    public static readonly Error ContentMismatch = Error.Validation("File.ContentMismatch", "محتوى الملف ليس صورة png أو jpeg أو webp.");

    /// <summary>Spec 10, I3: pictures are set and removed through the component, never as plain files.</summary>
    public static readonly Error UseImageEndpoint = Error.Validation("File.UseImageEndpoint", "صور المكوّنات تُرفع وتُحذف من رابط صورة المكوّن.");

    /// <summary>A2.</summary>
    public static readonly Error InvalidName = Error.Validation("File.InvalidName", "اسم الملف مطلوب (حتى 200 حرف) ولا يحتوي على مسارات.");

    /// <summary>A2.</summary>
    public static Error TooLarge(long maxBytes) => Error.TooLarge("File.TooLarge", $"حجم الملف يتجاوز الحد المسموح ({maxBytes / (1024 * 1024)} م.ب).");

    /// <summary>A2.</summary>
    public static readonly Error Empty = Error.Validation("File.Empty", "الملف فارغ.");

    /// <summary>A2.</summary>
    public static readonly Error TooMany = Error.Conflict("File.TooMany", "بلغ هذا السجل الحد الأقصى من الملفات المرفقة.");

    /// <summary>A3: purchase attachments name their stage; the others have none.</summary>
    public static readonly Error InvalidStage = Error.Validation("File.InvalidStage", "مرفقات طلب الشراء تحدد المرحلة، وباقي السجلات لا مرحلة لها.");

    /// <summary>A7.</summary>
    public static readonly Error StorageUnavailable = Error.Unavailable("File.StorageUnavailable", "مخزن الملفات غير متاح حالياً، حاول لاحقاً.");

    /// <summary>§3: the caller lacks the permission of the owner's kind.</summary>
    public static readonly Error Forbidden = Error.Forbidden("File.Forbidden", "لا تملك صلاحية هذا الكيان.");

    /// <summary>V1: only a DWG whose DXF copy is ready has a preview.</summary>
    public static readonly Error NoPreview = Error.NotFound("File.NoPreview", "لا توجد نسخة معاينة لهذا الملف بعد.");

    /// <summary>O1, O3: Office editing is switched off, or the file is not an Office document.</summary>
    public static readonly Error OfficeNotAvailable = Error.NotFound("File.OfficeNotAvailable", "فتح هذا الملف في المحرر غير متاح.");

    /// <summary>O1, O2: the token of an Office link is missing, wrong, for another file, or expired.</summary>
    public static readonly Error OfficeTokenInvalid = Error.Unauthorized("File.OfficeTokenInvalid", "رابط المحرر غير صالح أو منتهي.");

    /// <summary>O2: the edited file of the callback cannot be taken from the document server.</summary>
    public static readonly Error OfficeCallbackRefused = Error.Failure("File.OfficeCallbackRefused", "تعذّر حفظ الملف المعدّل من المحرر.");
}
