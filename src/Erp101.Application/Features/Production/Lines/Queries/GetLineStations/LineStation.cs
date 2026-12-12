using Erp101.Application.Features.Production.StationOperations.Common;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLineStations;

/// <summary>A station of the line with its price today and its operations in order (spec 21).</summary>
public sealed record LineStation(Guid Id, string Code, string Name, decimal HourlyRate, IReadOnlyList<StationOperationResponse> Operations);
