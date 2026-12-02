namespace Erp101.Application.Features.Production.OperationGroups.Common;

/// <summary>
/// A group of consecutive operations priced together (spec 12). <paramref name="StartDate"/> is the earliest hand-over and
/// <paramref name="FinishDate"/> the latest finish of its members (L11). <paramref name="Version"/> is sent as the ETag.
/// </summary>
public sealed record OperationGroupResponse(
    Guid Id,
    Guid NodeId,
    decimal UnitCost,
    IReadOnlyList<Guid> OperationIds,
    DateOnly StartDate,
    DateOnly FinishDate,
    uint Version);
