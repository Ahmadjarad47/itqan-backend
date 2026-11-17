using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionSchedule;

/// <summary>The Gantt chart: operations whose window overlaps [<paramref name="From"/>, <paramref name="To"/>] (either may be open).</summary>
public sealed record GetProductionScheduleQuery(Guid? ProjectId, DateOnly? From, DateOnly? To) : IQuery<IReadOnlyList<ScheduleItem>>;
