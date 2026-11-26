using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchaseById;

internal sealed class GetPurchaseByIdQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetPurchaseByIdQuery, PurchaseResponse>
{
    public async ValueTask<Result<PurchaseResponse>> Handle(GetPurchaseByIdQuery query, CancellationToken cancellationToken)
    {
        var purchase = await PurchaseLoader.LoadAsync(db, query.Id, forChange: false, cancellationToken);
        return purchase is null
            ? PurchaseErrors.NotFound
            : await PurchaseView.BuildAsync(db, purchase, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), cancellationToken);
    }
}
