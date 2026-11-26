using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTaskById;

/// <summary>The assignee's or a manager's view of one task, with its progress and history.</summary>
public sealed record GetTaskByIdQuery(Guid Id) : IQuery<TaskResponse>;
