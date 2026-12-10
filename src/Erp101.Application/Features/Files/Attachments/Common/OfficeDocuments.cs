using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Attachments.Common;

/// <summary>V3, O1: which files open in OnlyOffice, as which editor, and which of them can be edited and saved.</summary>
internal static class OfficeDocuments
{
    private static readonly Dictionary<string, string> Editors = new()
    {
        ["docx"] = "word", ["odt"] = "word",
        ["xlsx"] = "cell", ["ods"] = "cell", ["csv"] = "cell",
        ["pptx"] = "slide", ["odp"] = "slide",
    };

    private static readonly HashSet<string> Editable = ["docx", "xlsx", "pptx"];

    /// <summary>The editor (<c>word</c>, <c>cell</c>, <c>slide</c>) for the file name, or null when it is not an Office document.</summary>
    public static string? EditorOf(string fileName) => Editors.GetValueOrDefault(AttachmentRules.ExtensionOf(fileName));

    public static bool CanEdit(string fileName) => Editable.Contains(AttachmentRules.ExtensionOf(fileName));
}
