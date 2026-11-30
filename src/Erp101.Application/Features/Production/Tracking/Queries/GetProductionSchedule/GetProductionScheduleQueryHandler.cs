using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionSchedule;

internal sealed class GetProductionScheduleQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetProductionScheduleQuery, IReadOnlyList<ScheduleItem>>
{
    public async ValueTask<Result<IReadOnlyList<ScheduleItem>>> Handle(GetProductionScheduleQuery query, CancellationToken cancellationToken)
    {
        var rows = await (
                from o in db.Operations.AsNoTracking()
                join n in db.BomNodes on o.NodeId equals n.Id
                join p in db.Projects on n.ProjectId equals p.Id
                join w in db.Workstations on o.WorkstationId equals w.Id into stations
                from w in stations.DefaultIfEmpty()
                join d in db.Departments on o.DepartmentId equals d.Id into departments
                from d in departments.DefaultIfEmpty()
                where (query.ProjectId == null || p.Id == query.ProjectId)
                      && (query.From == null || o.LatestFinish >= query.From)
                      && (query.To == null || o.EarliestStart <= query.To)
                select new
                {
                    Operation = o,
                    NodeCode = n.Code,
                    NodeName = n.Name,
                    ProjectId = p.Id,
                    ProjectCode = p.Code,
                    Workstation = w == null ? null : w.Name,
                    Department = d == null ? null : d.Name,
                })
            .ToListAsync(cancellationToken);

        var projectIds = rows.Select(r => r.ProjectId).Distinct().ToList();
        var parents = await db.BomNodes.AsNoTracking().Where(n => projectIds.Contains(n.ProjectId))
            .ToDictionaryAsync(n => n.Id, n => n.ParentId, cancellationToken);
        int Level(Guid nodeId)
        {
            var level = 0;
            while (level < BomTree.MaxDepth && parents.GetValueOrDefault(nodeId) is { } parent)
            {
                (nodeId, level) = (parent, level + 1);
            }

            return level;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        return rows
            .OrderBy(r => r.ProjectCode, CodeComparer.Instance)
            .ThenBy(r => r.NodeCode, CodeComparer.Instance)
            .ThenBy(r => r.Operation.Sequence)
            .Select(r => new ScheduleItem(
                r.Operation.Id,
                r.Operation.NodeId,
                r.NodeCode,
                r.NodeName,
                Level(r.Operation.NodeId),
                r.ProjectId,
                r.ProjectCode,
                r.Operation.Sequence,
                r.Operation.Name,
                r.Operation.Location,
                r.Operation.Location switch
                {
                    OperationLocation.External => r.Operation.Subcontractor,
                    OperationLocation.Company => r.Department ?? string.Empty,
                    _ => r.Workstation ?? string.Empty,
                },
                r.Operation.WorkstationId,
                r.Operation.EarliestStart,
                r.Operation.LatestFinish,
                r.Operation.Completed ? 100 : r.Operation.ProgressPercent,
                r.Operation.Completed,
                r.Operation.IsLateOn(today),
                r.Operation.QcStatus))
            .ToList();
    }
}
