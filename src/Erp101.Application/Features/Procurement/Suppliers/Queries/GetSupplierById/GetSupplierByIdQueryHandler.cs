using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Suppliers.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSupplierById;

internal sealed class GetSupplierByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetSupplierByIdQuery, SupplierResponse>
{
    public async ValueTask<Result<SupplierResponse>> Handle(GetSupplierByIdQuery query, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.AsNoTracking().SingleOrDefaultAsync(s => s.Id == query.Id, cancellationToken);
        return supplier is null ? SupplierErrors.NotFound : supplier.ToResponse();
    }
}
