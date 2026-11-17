using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;

namespace Erp101.Application.Features.Production.Workstations.Commands.UpdateWorkstation;

public sealed record UpdateWorkstationCommand(Guid Id, string Code, string Name, decimal HourlyRate, Guid DepartmentId, uint ExpectedVersion)
    : ICommand<WorkstationResponse>;
