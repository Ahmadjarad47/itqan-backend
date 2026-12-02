using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;

namespace Erp101.Application.Features.Production.Workstations.Commands.RemoveWorkstationRate;

/// <summary>L3: only a price that has not come into force yet.</summary>
public sealed record RemoveWorkstationRateCommand(Guid Id, Guid RateId, uint ExpectedVersion) : ICommand<WorkstationResponse>;
