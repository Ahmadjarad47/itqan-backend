using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLineStations;

/// <summary>Spec 21, S2: the line's stations by code, each with its operation list, to build a route from.</summary>
public sealed record GetLineStationsQuery(Guid LineId) : IQuery<IReadOnlyList<LineStation>>;
