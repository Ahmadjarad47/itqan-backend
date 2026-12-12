namespace Erp101.Application.Features.Production.StationOperations.Common;

/// <summary>One operation of a station's list (spec 21), with its station. <paramref name="Version"/> is sent as the ETag.</summary>
public sealed record StationOperationResponse(
    Guid Id,
    Guid WorkstationId,
    string WorkstationCode,
    string WorkstationName,
    int Order,
    string Name,
    decimal SetupMinutes,
    decimal RunMinutesPerUnit,
    uint Version);
