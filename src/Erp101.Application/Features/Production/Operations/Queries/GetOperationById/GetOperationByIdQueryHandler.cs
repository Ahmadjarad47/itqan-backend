using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Queries.GetOperationById;

internal sealed class GetOperationByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetOperationByIdQuery, OperationResponse>
{
    public async ValueTask<Result<OperationResponse>> Handle(GetOperationByIdQuery query, CancellationToken cancellationToken)
    {
        var (operation, route) = await RouteLoader.ForOperationAsync(db, query.Id, forChange: false, cancellationToken);
        return operation is null || route is null ? OperationErrors.NotFound : operation.ToResponse(route.LotSize);
    }
}
