using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Workstations.Queries.GetWorkstations;

/// <summary>All workstations, ordered by code (a factory has tens at most).</summary>
public sealed record GetWorkstationsQuery : IQuery<IReadOnlyList<WorkstationListItem>>;
