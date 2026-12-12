using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;

namespace Erp101.Application.Features.Production.Operations.Commands.AddOperationsFromLine;

/// <summary>
/// Spec 21: adds to the end of a make component's route, in the order sent, the ticked operations of the line's stations kept in the pick.
/// Returns the operations added.
/// </summary>
public sealed record AddOperationsFromLineCommand(Guid NodeId, Guid LineId, IReadOnlyList<LineStationPick> Stations)
    : ICommand<IReadOnlyList<OperationResponse>>;
