using Erp101.Domain.Common;

namespace Erp101.Domain.People;

public static class AuthErrors
{
    /// <summary>Same message whether the email exists or not, so it reveals nothing.</summary>
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "Auth.InvalidCredentials", "البريد أو كلمة السر غير صحيحة.");

    public static readonly Error LockedOut = Error.Unauthorized(
        "Auth.LockedOut", "تم قفل الحساب مؤقتاً بسبب محاولات دخول خاطئة متكررة. حاول بعد 15 دقيقة.");

    public static readonly Error InvalidRefreshToken = Error.Unauthorized(
        "Auth.InvalidRefreshToken", "انتهت الجلسة. سجّل الدخول من جديد.");

    public static readonly Error WrongCurrentPassword = Error.Failure(
        "Auth.WrongCurrentPassword", "كلمة السر الحالية غير صحيحة.");

    public static Error WeakPassword(string details) => Error.Validation("Auth.WeakPassword", details);
}
