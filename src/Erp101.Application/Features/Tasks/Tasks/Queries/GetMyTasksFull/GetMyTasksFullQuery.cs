using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasksFull;

/// <summary><c>GET tasks/mine?view=full</c>: the caller's own tasks as in the list, each item what <c>GET tasks/{id}</c> returns.</summary>
public sealed record GetMyTasksFullQuery(bool OpenOnly = false) : IQuery<IReadOnlyList<TaskResponse>>;
