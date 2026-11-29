using Erp101.Domain.Common;

namespace Erp101.Domain.People;

public static class AuthErrors
{
    /// <summary>The one answer to a failed sign-in, locked or not, whether the email exists or not, so it reveals nothing.</summary>
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "Auth.InvalidCredentials", "البريد أو كلمة السر غير صحيحة، أو أُوقف الدخول مؤقتاً بعد محاولات خاطئة متكررة.");

    /// <summary>Only for a signed-in employee checking their own current password.</summary>
    public static readonly Error TooManyAttempts = Error.TooManyRequests(
        "Auth.TooManyAttempts", "محاولات خاطئة كثيرة. حاول بعد 15 دقيقة.");

    public static readonly Error InvalidRefreshToken = Error.Unauthorized(
        "Auth.InvalidRefreshToken", "انتهت الجلسة. سجّل الدخول من جديد.");

    public static readonly Error WrongCurrentPassword = Error.Failure(
        "Auth.WrongCurrentPassword", "كلمة السر الحالية غير صحيحة.");

    public static readonly Error PasswordChangeRequired = Error.Forbidden(
        "Auth.PasswordChangeRequired", "غيّر كلمة السر أولاً للمتابعة.");

    public static Error WeakPassword(string details) => Error.Validation("Auth.WeakPassword", details);
}
