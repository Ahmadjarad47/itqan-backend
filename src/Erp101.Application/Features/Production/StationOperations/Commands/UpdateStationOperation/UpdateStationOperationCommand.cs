using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;

namespace Erp101.Application.Features.Production.StationOperations.Commands.UpdateStationOperation;

/// <summary>Spec 21, S1: name and minutes; another station moves it to the end of that station's list.</summary>
public sealed record UpdateStationOperationCommand(
    Guid Id, Guid WorkstationId, string Name, decimal? SetupMinutes, decimal? RunMinutesPerUnit, uint ExpectedVersion)
    : ICommand<StationOperationResponse>;
