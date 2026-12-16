using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLines;

internal sealed class GetLinesQueryHandler(IApplicationDbContext db) : IQueryHandler<GetLinesQuery, IReadOnlyList<LineListItem>>
{
    public async ValueTask<Result<IReadOnlyList<LineListItem>>> Handle(GetLinesQuery query, CancellationToken cancellationToken) =>
        await db.Lines.AsNoTracking()
            .OrderBy(l => l.Code)
            .Select(l => new LineListItem(l.Id, l.Code, l.Name, l.Kind, db.Workstations.Count(w => w.LineId == l.Id), l.Version))
            .ToListAsync(cancellationToken);
}
