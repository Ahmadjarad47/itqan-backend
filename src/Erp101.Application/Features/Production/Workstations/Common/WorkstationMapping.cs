using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Workstations.Common;

internal static class WorkstationMapping
{
    public static WorkstationResponse ToResponse(this Workstation workstation) =>
        new(workstation.Id, workstation.Code, workstation.Name, workstation.HourlyRate, workstation.DepartmentId, workstation.Version);
}
