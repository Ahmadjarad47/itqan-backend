using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.StationOperations.Queries.GetStationOperationById;

internal sealed class GetStationOperationByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetStationOperationByIdQuery, StationOperationResponse>
{
    public async ValueTask<Result<StationOperationResponse>> Handle(GetStationOperationByIdQuery query, CancellationToken cancellationToken)
    {
        var row = await StationOperationReader.Query(db, o => o.Id == query.Id).SingleOrDefaultAsync(cancellationToken);
        return row is null ? StationOperationErrors.NotFound : row;
    }
}
