using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.OperationGroups.Common;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.CreateOperationGroup;

/// <summary>
/// L10, L11: two or more consecutive operations of the component, done outside the factory by the same party, priced together
/// (<paramref name="UnitCost"/> for one unit of the component).
/// </summary>
public sealed record CreateOperationGroupCommand(Guid NodeId, IReadOnlyList<Guid> OperationIds, decimal UnitCost) : ICommand<OperationGroupResponse>;
