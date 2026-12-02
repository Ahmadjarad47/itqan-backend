using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Workstations.Common;

internal static class WorkstationMapping
{
    /// <summary>The station with its rates (loaded) as of <paramref name="today"/>.</summary>
    public static WorkstationResponse ToResponse(this Workstation workstation, DateOnly today)
    {
        var inForce = workstation.Rates.Where(r => r.EffectiveFrom <= today).MaxBy(r => r.EffectiveFrom)?.Id;
        return new(
            workstation.Id,
            workstation.Code,
            workstation.Name,
            workstation.RateOn(today),
            workstation.DepartmentId,
            workstation.LineId,
            [.. workstation.Rates.OrderByDescending(r => r.EffectiveFrom).Select(r => new WorkstationRateResponse(r.Id, r.Rate, r.EffectiveFrom, r.Id == inForce))],
            workstation.Version);
    }
}
