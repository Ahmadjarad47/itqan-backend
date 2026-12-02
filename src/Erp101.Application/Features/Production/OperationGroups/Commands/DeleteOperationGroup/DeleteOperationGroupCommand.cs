using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.DeleteOperationGroup;

/// <summary>Takes the group apart: each of its operations is priced alone again (L11).</summary>
public sealed record DeleteOperationGroupCommand(Guid Id, uint ExpectedVersion) : ICommand;
