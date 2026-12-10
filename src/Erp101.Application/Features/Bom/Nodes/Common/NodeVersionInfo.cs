namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>Spec 19: what a component response says about the versions of a variable component.</summary>
public sealed record NodeVersionInfo(string? CurrentVersionCode, int ActiveVersionCount)
{
    public static readonly NodeVersionInfo None = new(null, 0);
}
