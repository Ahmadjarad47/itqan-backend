using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Commands.SetCurrentVersion;

internal sealed class SetCurrentVersionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<SetCurrentVersionCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(SetCurrentVersionCommand command, CancellationToken cancellationToken)
    {
        var (node, tree) = await BomNodeLoader.LoadWithTreeAsync(db, command.Id, forChange: true, cancellationToken);
        if (node is null)
        {
            return BomNodeErrors.NotFound;
        }

        if (!node.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        if (!node.IsVariable)
        {
            return VersioningErrors.NotVariable;
        }

        var version = await db.NodeVersions.SingleOrDefaultAsync(v => v.Id == command.VersionId, cancellationToken);
        if (version is null)
        {
            return VersioningErrors.VersionNotFound;
        }

        var set = node.SetCurrentVersion(version); // K1: one of its own active versions
        if (set.IsFailure)
        {
            return set.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return node.ToResponse(tree, await NodeMaterials.LoadAsync(db, node, cancellationToken), await BomNodeOwners.NameAsync(db, node, cancellationToken), await NodeVersionInfos.LoadAsync(db, node, cancellationToken));
    }
}
