using Erp101.Domain.Common;

namespace Erp101.Domain.Backups;

/// <summary>Rule numbers refer to docs/modules/20-backups.md §5.</summary>
public static class BackupErrors
{
    /// <summary>B1.</summary>
    public static readonly Error AdministratorOnly = Error.Forbidden(
        "Backup.AdministratorOnly", "النسخ الاحتياطي والاستعادة لمدير النظام فقط.");

    /// <summary>B2.</summary>
    public static readonly Error Busy = Error.Conflict(
        "Backup.Busy", "توجد عملية نسخ احتياطي أو استعادة قيد التنفيذ. انتظر حتى تنتهي ثم أعد المحاولة.");

    /// <summary>B4.</summary>
    public static readonly Error DiskFull = Error.InsufficientStorage(
        "Backup.DiskFull", "لا توجد مساحة كافية على القرص لإنشاء النسخة الاحتياطية.");

    /// <summary>B5.</summary>
    public static readonly Error NotReady = Error.Conflict(
        "Backup.NotReady", "النسخة الاحتياطية غير جاهزة. يمكن تنزيل أو استعادة النسخ الجاهزة فقط.");

    /// <summary>B5.</summary>
    public static readonly Error Running = Error.Conflict(
        "Backup.Running", "النسخة الاحتياطية قيد الإنشاء ولا يمكن حذفها الآن.");

    /// <summary>B6.</summary>
    public static readonly Error ConfirmationMismatch = Error.Validation(
        "Backup.ConfirmationMismatch", "اسم النسخة المكتوب لا يطابق اسم النسخة المراد استعادتها.");

    /// <summary>B7.</summary>
    public static readonly Error NewerVersion = Error.Conflict(
        "Backup.NewerVersion", "هذه النسخة أُنشئت بإصدار أحدث من النظام ولا يمكن استعادتها هنا. حدّث النظام أولاً.");

    /// <summary>B13.</summary>
    public static readonly Error LinkInvalid = Error.NotFound(
        "Backup.LinkInvalid", "رابط التنزيل غير صالح أو انتهت صلاحيته أو استُخدم من قبل.");

    public static readonly Error NotFound = Error.NotFound("Backup.NotFound", "النسخة الاحتياطية غير موجودة.");

    /// <summary>pg_dump / pg_restore cannot be started (spec 20 §7).</summary>
    public static readonly Error ToolsUnavailable = Error.Unavailable(
        "Backup.ToolsUnavailable", "أدوات النسخ الاحتياطي (pg_dump و pg_restore) غير متاحة على الخادم.");

    /// <summary>The object store cannot be read for the backup.</summary>
    public static readonly Error StorageUnavailable = Error.Unavailable(
        "Backup.StorageUnavailable", "تعذّر الوصول إلى مخزن الملفات.");

    /// <summary>B9: what every request but the status and the health check gets while a restore runs.</summary>
    public static readonly Error Maintenance = Error.Unavailable(
        "System.Maintenance", "النظام قيد الاستعادة من نسخة احتياطية. انتظر قليلاً ثم أعد المحاولة.");
}
