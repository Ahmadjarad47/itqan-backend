using Erp101.Application.Features.Production.Operations.Commands.AddOperationsFromLine;

namespace Erp101.Api.Endpoints.Production.Operations.AddOperationsFromLine;

public sealed record AddOperationsFromLineRequest(Guid LineId, IReadOnlyList<LineStationPick> Stations);
