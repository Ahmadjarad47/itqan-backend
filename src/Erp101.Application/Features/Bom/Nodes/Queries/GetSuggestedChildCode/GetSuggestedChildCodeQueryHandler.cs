using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetSuggestedChildCode;

internal sealed class GetSuggestedChildCodeQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetSuggestedChildCodeQuery, SuggestedCodeResponse>
{
    public async ValueTask<Result<SuggestedCodeResponse>> Handle(GetSuggestedChildCodeQuery query, CancellationToken cancellationToken)
    {
        var (parent, tree) = await BomNodeLoader.LoadWithTreeAsync(db, query.ParentId, forChange: false, cancellationToken);
        if (parent is null)
        {
            return BomNodeErrors.NotFound;
        }

        var level = tree.Level(parent.Id) + 1;
        return new SuggestedCodeResponse(await BomNodeChecks.SuggestChildCodeAsync(db, parent, cancellationToken), level, BomLevels.Title(level));
    }
}
