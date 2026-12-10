using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetBomNodeById;

internal sealed class GetBomNodeByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetBomNodeByIdQuery, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(GetBomNodeByIdQuery query, CancellationToken cancellationToken)
    {
        var (node, tree) = await BomNodeLoader.LoadWithTreeAsync(db, query.Id, forChange: false, cancellationToken);
        return node is null ? BomNodeErrors.NotFound : node.ToResponse(tree, await NodeMaterials.LoadAsync(db, node, cancellationToken), await BomNodeOwners.NameAsync(db, node, cancellationToken), await NodeVersionInfos.LoadAsync(db, node, cancellationToken));
    }
}
