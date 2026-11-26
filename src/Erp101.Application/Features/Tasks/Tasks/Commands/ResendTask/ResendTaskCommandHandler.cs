using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.ResendTask;

internal sealed class ResendTaskCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<ResendTaskCommand, TaskResponse>
{
    public ValueTask<Result<TaskResponse>> Handle(ResendTaskCommand command, CancellationToken cancellationToken) =>
        TaskChange.ApplyAsync(db, unitOfWork, time, user, access, command.Id, command.ExpectedVersion, TaskActor.Manager, async (task, caller, _, now) =>
        {
            var assignee = await TaskChecks.AssigneeInDepartmentAsync(db, command.DepartmentId, command.AssigneeId, cancellationToken);
            return assignee.IsFailure ? assignee : task.Resend(command.DepartmentId, command.AssigneeId, command.Note ?? string.Empty, caller.Id, now);
        }, cancellationToken);
}
