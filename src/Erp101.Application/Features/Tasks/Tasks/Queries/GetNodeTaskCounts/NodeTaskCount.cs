namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetNodeTaskCounts;

/// <summary>Open (not completed, not archived) tasks on a component and on every component below it.</summary>
public sealed record NodeTaskCount(Guid NodeId, int Open);
