using System.Diagnostics;

namespace Erp101.Api.Infrastructure;

/// <summary>
/// One place for the shape of every error response (RFC 9457 problem+json):
/// an Arabic title per status code and a <c>traceId</c> to find the request in Seq.
/// Applies to Result failures, validation errors, unhandled exceptions and empty status codes (404, 405…).
/// </summary>
public static class ProblemDetailsSetup
{
    private static readonly Dictionary<int, string> Titles = new()
    {
        [StatusCodes.Status400BadRequest] = "طلب غير صالح",
        [StatusCodes.Status401Unauthorized] = "يجب تسجيل الدخول",
        [StatusCodes.Status403Forbidden] = "غير مسموح",
        [StatusCodes.Status404NotFound] = "غير موجود",
        [StatusCodes.Status405MethodNotAllowed] = "العملية غير مدعومة على هذا الرابط",
        [StatusCodes.Status409Conflict] = "تعارض مع بيانات موجودة",
        [StatusCodes.Status412PreconditionFailed] = "تم تعديل السجل من مستخدم آخر",
        [StatusCodes.Status413PayloadTooLarge] = "حجم الطلب أكبر من المسموح",
        [StatusCodes.Status415UnsupportedMediaType] = "صيغة الطلب غير مدعومة",
        [StatusCodes.Status422UnprocessableEntity] = "مخالفة لقاعدة عمل",
        [StatusCodes.Status428PreconditionRequired] = "رقم نسخة السجل مطلوب",
        [StatusCodes.Status429TooManyRequests] = "طلبات كثيرة، حاول لاحقاً",
        [StatusCodes.Status500InternalServerError] = "خطأ في الخادم",
        [StatusCodes.Status503ServiceUnavailable] = "الخدمة غير متاحة حالياً",
        [StatusCodes.Status507InsufficientStorage] = "لا توجد مساحة كافية على الخادم",
    };

    public static IServiceCollection AddArabicProblemDetails(this IServiceCollection services) =>
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;
            if (problem.Status is { } status && Titles.TryGetValue(status, out var title))
            {
                problem.Title = title;
            }

            // A body that does not bind (an empty date, text in a number) ends as a bare 400: say what to check instead of the title alone.
            if (problem.Status == StatusCodes.Status400BadRequest && string.IsNullOrEmpty(problem.Detail)
                && problem is not HttpValidationProblemDetails { Errors.Count: > 0 })
            {
                problem.Detail = "تعذّرت قراءة الطلب: أحد الحقول فارغ أو بصيغة غير صحيحة (مثل التاريخ أو الرقم).";
                problem.Extensions.TryAdd("code", "Request.Malformed");
            }

            problem.Type = null;
            problem.Instance = $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
            problem.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
        });
}
