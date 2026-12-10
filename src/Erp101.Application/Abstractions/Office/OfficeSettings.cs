namespace Erp101.Application.Abstractions.Office;

/// <summary>Spec 18 §5: the OnlyOffice Document Server (section <c>OnlyOffice</c>). With <see cref="Enabled"/> false, Office files only download.</summary>
public sealed class OfficeSettings
{
    public const string Section = "OnlyOffice";

    public bool Enabled { get; init; }

    /// <summary>The secret shared with the document server (its JWT secret). At least 32 characters.</summary>
    public string JwtSecret { get; init; } = string.Empty;

    /// <summary>How the API reaches the document server, for example <c>http://office</c>. Callback downloads are allowed only from here.</summary>
    public string DocServerInternalUrl { get; init; } = string.Empty;

    /// <summary>
    /// Optional: the address the document server puts in its callbacks when it sits behind the reverse proxy (for example
    /// <c>https://erp.example.com/office</c>). A download from there is made from <see cref="DocServerInternalUrl"/> instead; any other address is refused.
    /// </summary>
    public string DocServerPublicUrl { get; init; } = string.Empty;

    /// <summary>How the document server reaches the API, for example <c>http://erp101:8000</c>.</summary>
    public string ApiInternalUrl { get; init; } = string.Empty;

    /// <summary>The browser's path to the document server behind the reverse proxy.</summary>
    public string PublicPath { get; init; } = "/office";
}
