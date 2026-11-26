using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Chat.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Chat.Queries.GetTaskMessages;

internal sealed class GetTaskMessagesQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetTaskMessagesQuery, IReadOnlyList<TaskMessageResponse>>
{
    public async ValueTask<Result<IReadOnlyList<TaskMessageResponse>>> Handle(GetTaskMessagesQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskChatAccess.CallerAsync(db, user, access, query.TaskId, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        return await (
                from m in db.TaskMessages.AsNoTracking()
                where m.TaskId == query.TaskId
                join e in db.Employees on m.AuthorId equals e.Id
                orderby m.At, m.Id
                select new TaskMessageResponse(m.Id, m.TaskId, m.AuthorId, e.Name, m.At, m.Text))
            .ToListAsync(cancellationToken);
    }
}
