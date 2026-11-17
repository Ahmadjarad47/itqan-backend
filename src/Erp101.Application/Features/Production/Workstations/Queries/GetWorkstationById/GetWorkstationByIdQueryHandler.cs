using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Workstations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Queries.GetWorkstationById;

internal sealed class GetWorkstationByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetWorkstationByIdQuery, WorkstationResponse>
{
    public async ValueTask<Result<WorkstationResponse>> Handle(GetWorkstationByIdQuery query, CancellationToken cancellationToken)
    {
        var workstation = await db.Workstations.AsNoTracking().SingleOrDefaultAsync(w => w.Id == query.Id, cancellationToken);
        return workstation is null ? WorkstationErrors.NotFound : workstation.ToResponse();
    }
}
