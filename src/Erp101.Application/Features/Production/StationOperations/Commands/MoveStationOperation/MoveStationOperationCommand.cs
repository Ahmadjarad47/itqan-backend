using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;

namespace Erp101.Application.Features.Production.StationOperations.Commands.MoveStationOperation;

/// <summary>Spec 21, S1: one place up (-1) or down (+1) in its station's list, swapping with that neighbour. At an end nothing changes.</summary>
public sealed record MoveStationOperationCommand(Guid Id, int Step, uint ExpectedVersion) : ICommand<StationOperationResponse>;
