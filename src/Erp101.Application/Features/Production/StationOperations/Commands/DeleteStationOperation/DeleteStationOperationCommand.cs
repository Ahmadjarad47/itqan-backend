using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.StationOperations.Commands.DeleteStationOperation;

/// <summary>Spec 21, S6: routes keep their copies, so a station operation is always removable.</summary>
public sealed record DeleteStationOperationCommand(Guid Id, uint ExpectedVersion) : ICommand;
