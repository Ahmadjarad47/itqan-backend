using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;

namespace Erp101.Application.Features.Production.Workstations.Commands.AddWorkstationRate;

/// <summary>L3: a new price from a date (a new row; the ones before it stay).</summary>
public sealed record AddWorkstationRateCommand(Guid Id, decimal Rate, DateOnly EffectiveFrom, uint ExpectedVersion) : ICommand<WorkstationResponse>;
