using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.OperationGroups.Common;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.UpdateOperationGroup;

/// <summary>L11: the price of the group for one unit of the component.</summary>
public sealed record UpdateOperationGroupCommand(Guid Id, decimal UnitCost, uint ExpectedVersion) : ICommand<OperationGroupResponse>;
