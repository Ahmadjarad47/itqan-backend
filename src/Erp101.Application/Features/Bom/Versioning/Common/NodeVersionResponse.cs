namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>One version of a variable component. <see cref="Code"/> is derived (C14); <see cref="Used"/> versions can only be retired (C3); <see cref="Current"/> is the component's current version (spec 19, K1).</summary>
public sealed record NodeVersionResponse(
    Guid Id,
    Guid NodeId,
    int Number,
    string Code,
    string Description,
    Guid? MaterialId,
    bool Retired,
    bool Used,
    uint Version,
    bool Current = false);
