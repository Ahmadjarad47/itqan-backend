using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetNodeTaskCounts;

public sealed record GetNodeTaskCountsQuery(Guid ProjectId) : IQuery<IReadOnlyList<NodeTaskCount>>;
