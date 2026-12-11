using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetNodeTasks;

/// <summary>Someone who does not manage tasks gets their own tasks only.</summary>
internal sealed class GetNodeTasksQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetNodeTasksQuery, PagedList<TaskListItem>>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<PagedList<TaskListItem>>> Handle(GetNodeTasksQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<PagedList<TaskListItem>>> RunAsync(GetNodeTasksQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var projectId = await db.BomNodes.AsNoTracking()
            .Where(n => n.Id == query.NodeId)
            .Select(n => (Guid?)n.ProjectId)
            .SingleOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return BomNodeErrors.NotFound;
        }

        var nodes = await db.BomNodes.AsNoTracking().Where(n => n.ProjectId == projectId).ToListAsync(cancellationToken);
        var subtree = new BomTree(nodes).Descendants(query.NodeId).Select(n => n.Id).Append(query.NodeId).ToList();

        var tasks = db.Tasks.AsNoTracking().Where(t => !t.Archived && t.NodeId != null && subtree.Contains(t.NodeId.Value));
        if (!caller.Value.CanManage)
        {
            tasks = tasks.Where(t => t.AssigneeId == caller.Value.Id);
        }

        var total = await tasks.CountAsync(cancellationToken);
        var page = await tasks
            .Include(t => t.Progress)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Number)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var lookups = await TaskLookups.LoadAsync(db, page, caller.Value.Id, cancellationToken);
        return new PagedList<TaskListItem>(
            [.. page.Select(t => TaskView.ToListItem(t, lookups, today))], Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
