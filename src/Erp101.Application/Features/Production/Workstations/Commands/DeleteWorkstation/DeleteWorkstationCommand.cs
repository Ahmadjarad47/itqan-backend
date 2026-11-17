using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Workstations.Commands.DeleteWorkstation;

/// <summary>R13: a station used by operations stays.</summary>
public sealed record DeleteWorkstationCommand(Guid Id, uint ExpectedVersion) : ICommand;
