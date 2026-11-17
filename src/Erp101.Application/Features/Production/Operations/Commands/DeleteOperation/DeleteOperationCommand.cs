using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Operations.Commands.DeleteOperation;

/// <summary>Inputs of other operations that pointed at this one are dropped with it.</summary>
public sealed record DeleteOperationCommand(Guid Id, uint ExpectedVersion) : ICommand;
