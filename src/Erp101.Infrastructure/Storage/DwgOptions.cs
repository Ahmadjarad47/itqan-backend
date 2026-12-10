namespace Erp101.Infrastructure.Storage;

/// <summary>V1: the DWG to DXF conversion (section <c>Files</c>, next to <c>MaxBytes</c>).</summary>
public sealed class DwgOptions
{
    public const string Section = "Files";

    /// <summary>The LibreDWG converter, <c>dwg2dxf</c> from the <c>libredwg-tools</c> package; a name found on the PATH or a full path.</summary>
    public string DwgConverterPath { get; set; } = "dwg2dxf";

    /// <summary>False keeps the background worker off (tests drive <see cref="DwgPreviewProcessor"/> themselves).</summary>
    public bool DwgPreviewEnabled { get; set; } = true;

    /// <summary>A conversion that runs longer is killed and the file is marked failed.</summary>
    public int DwgConverterTimeoutSeconds { get; set; } = 60;
}
