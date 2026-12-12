namespace Erp101.Application.Features.Production.Workstations.Common;

/// <summary>
/// One workstation. <paramref name="HourlyRate"/> is its price today; <paramref name="Rates"/> is the whole history (spec 12, L2).
/// <paramref name="Version"/> is sent as the ETag and covers the rates.
/// </summary>
public sealed record WorkstationResponse(
    Guid Id,
    string Code,
    string Name,
    decimal HourlyRate,
    Guid? DepartmentId,
    Guid? LineId,
    IReadOnlyList<WorkstationRateResponse> Rates,
    uint Version);
