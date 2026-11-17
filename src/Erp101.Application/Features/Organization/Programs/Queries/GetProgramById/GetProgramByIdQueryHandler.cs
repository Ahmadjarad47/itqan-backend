using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Programs.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Programs.Queries.GetProgramById;

internal sealed class GetProgramByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProgramByIdQuery, ProgramResponse>
{
    public async ValueTask<Result<ProgramResponse>> Handle(GetProgramByIdQuery query, CancellationToken cancellationToken)
    {
        var program = await db.Programs.AsNoTracking().SingleOrDefaultAsync(p => p.Id == query.Id, cancellationToken);
        return program is null ? ProgramErrors.NotFound : program.ToResponse();
    }
}
