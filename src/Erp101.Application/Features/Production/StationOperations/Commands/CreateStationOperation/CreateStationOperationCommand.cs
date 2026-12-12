using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;

namespace Erp101.Application.Features.Production.StationOperations.Commands.CreateStationOperation;

/// <summary>Spec 21, S1: a new operation at the end of the station's list. Missing minutes take 15 / 30.</summary>
public sealed record CreateStationOperationCommand(Guid WorkstationId, string Name, decimal? SetupMinutes, decimal? RunMinutesPerUnit)
    : ICommand<StationOperationResponse>;
