using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetSuggestedMaterialCode;

internal sealed class GetSuggestedMaterialCodeQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetSuggestedMaterialCodeQuery, SuggestedMaterialCodeResponse>
{
    public async ValueTask<Result<SuggestedMaterialCodeResponse>> Handle(GetSuggestedMaterialCodeQuery query, CancellationToken cancellationToken) =>
        new SuggestedMaterialCodeResponse(await MaterialChecks.SuggestCodeAsync(db, query.CategoryId, query.NatureId, cancellationToken));
}
