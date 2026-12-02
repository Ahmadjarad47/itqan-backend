using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Lines.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Lines.Queries.GetLineById;

internal sealed class GetLineByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetLineByIdQuery, LineResponse>
{
    public async ValueTask<Result<LineResponse>> Handle(GetLineByIdQuery query, CancellationToken cancellationToken)
    {
        var line = await db.Lines.AsNoTracking().SingleOrDefaultAsync(l => l.Id == query.Id, cancellationToken);
        return line is null ? LineErrors.NotFound : line.ToResponse();
    }
}
