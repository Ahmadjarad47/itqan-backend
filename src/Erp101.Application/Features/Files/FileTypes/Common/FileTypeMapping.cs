using System.Text.Json;
using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.FileTypes.Common;

internal static class FileTypeMapping
{
    public static FileTypeResponse ToResponse(this FileTypeRule rule) =>
        new(JsonNamingPolicy.KebabCaseLower.ConvertName(rule.Kind.ToString()), LabelOf(rule.Kind), rule.Extensions, rule.Version);

    public static string LabelOf(AttachmentKind kind) => kind switch
    {
        AttachmentKind.Drawing2d => "رسم ثنائي الأبعاد",
        AttachmentKind.Model3d => "نموذج ثلاثي الأبعاد",
        AttachmentKind.Quality => "استمارة مراقبة الجودة",
        AttachmentKind.Document => "مستند",
        _ => kind.ToString(),
    };
}
