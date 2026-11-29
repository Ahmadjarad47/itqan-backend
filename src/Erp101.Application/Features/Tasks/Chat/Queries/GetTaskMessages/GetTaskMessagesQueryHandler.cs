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
    private const int PageSize = 200;

    public async ValueTask<Result<IReadOnlyList<TaskMessageResponse>>> Handle(GetTaskMessagesQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskChatAccess.CallerAsync(db, user, access, query.TaskId, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var messages = db.TaskMessages.AsNoTracking().Where(m => m.TaskId == query.TaskId);
        if (query.Before is { } before)
        {
            var anchor = await messages.Where(m => m.Id == before).Select(m => (DateTimeOffset?)m.At).SingleOrDefaultAsync(cancellationToken);
            if (anchor is { } at)
            {
                messages = messages.Where(m => m.At < at || (m.At == at && m.Id.CompareTo(before) < 0));
            }
        }

        var newest = await (
                from m in messages
                join e in db.Employees on m.AuthorId equals e.Id
                orderby m.At descending, m.Id descending
                select new TaskMessageResponse(m.Id, m.TaskId, m.AuthorId, e.Name, m.At, m.Text))
            .Take(PageSize)
            .ToListAsync(cancellationToken);
        newest.Reverse();
        return newest;
    }
}
