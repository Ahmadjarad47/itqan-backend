namespace Erp101.Domain.Files;

/// <summary>Whether a file has a viewable copy (spec 18, V1): a DWG is converted to DXF in the background. Sent as kebab-case text.</summary>
public enum PreviewStatus
{
    None = 0,
    Pending = 1,
    Ready = 2,
    Failed = 3,
}
