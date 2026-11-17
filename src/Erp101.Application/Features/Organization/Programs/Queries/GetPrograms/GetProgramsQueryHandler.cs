using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Programs.Queries.GetPrograms;

internal sealed class GetProgramsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProgramsQuery, IReadOnlyList<ProgramListItem>>
{
    public async ValueTask<Result<IReadOnlyList<ProgramListItem>>> Handle(GetProgramsQuery query, CancellationToken cancellationToken) =>
        await db.Programs
            .AsNoTracking()
            .OrderBy(p => p.Code)
            .Select(p => new ProgramListItem(p.Id, p.Code, p.Name, p.Description, db.Projects.Count(x => x.ProgramId == p.Id)))
            .ToListAsync(cancellationToken);
}
