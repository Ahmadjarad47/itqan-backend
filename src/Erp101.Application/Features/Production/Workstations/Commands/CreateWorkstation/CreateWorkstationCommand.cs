using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;

namespace Erp101.Application.Features.Production.Workstations.Commands.CreateWorkstation;

public sealed record CreateWorkstationCommand(string? Code, string Name, decimal HourlyRate, Guid? DepartmentId, Guid? LineId = null) : ICommand<WorkstationResponse>;
