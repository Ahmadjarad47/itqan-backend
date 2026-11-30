using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetNodeTaskCounts;

/// <summary>Someone who does not manage tasks gets the counts of their own tasks only.</summary>
internal sealed class GetNodeTaskCountsQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetNodeTaskCountsQuery, IReadOnlyList<NodeTaskCount>>
{
    public async ValueTask<Result<IReadOnlyList<NodeTaskCount>>> Handle(GetNodeTaskCountsQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        if (!await db.Projects.AsNoTracking().AnyAsync(p => p.Id == query.ProjectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var open = db.Tasks.AsNoTracking()
            .Where(t => t.ProjectId == query.ProjectId && t.NodeId != null && !t.Archived && t.Status != WorkTaskStatus.Completed);
        if (!caller.Value.CanManage)
        {
            open = open.Where(t => t.AssigneeId == caller.Value.Id);
        }

        var perNode = await open.GroupBy(t => t.NodeId!.Value)
            .Select(g => new { NodeId = g.Key, Open = g.Count() })
            .ToListAsync(cancellationToken);
        var parents = await db.BomNodes.AsNoTracking()
            .Where(n => n.ProjectId == query.ProjectId)
            .ToDictionaryAsync(n => n.Id, n => n.ParentId, cancellationToken);

        var totals = new Dictionary<Guid, int>();
        foreach (var node in perNode)
        {
            // each task counts on its component and on every one above it
            for (Guid? id = node.NodeId; id is { } current && parents.ContainsKey(current); id = parents[current])
            {
                totals[current] = totals.GetValueOrDefault(current) + node.Open;
            }
        }

        return totals.Select(t => new NodeTaskCount(t.Key, t.Value)).ToList();
    }
}
