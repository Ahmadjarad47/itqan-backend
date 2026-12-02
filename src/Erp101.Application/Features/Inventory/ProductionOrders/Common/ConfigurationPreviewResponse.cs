namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>
/// The answer of <c>configurations/resolve</c> (spec 13): nothing is saved. <see cref="Requirements"/>, <see cref="Unchecked"/> and
/// <see cref="Warnings"/> are only filled when the configuration is <see cref="Complete"/>.
/// </summary>
public sealed record ConfigurationPreviewResponse(
    IReadOnlyList<ResolvedComponentResponse> Components,
    bool Complete,
    IReadOnlyList<RequirementResponse> Requirements,
    IReadOnlyList<UncheckedPart> Unchecked,
    IReadOnlyList<LevelWarning> Warnings);
