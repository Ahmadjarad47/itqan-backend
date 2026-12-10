using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Commands.ClearNodeImage;

internal sealed class ClearNodeImageCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<ClearNodeImageCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(ClearNodeImageCommand command, CancellationToken cancellationToken)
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

        if (node.ImageId is null)
        {
            return BomNodeErrors.ImageNotFound; // I5
        }

        var pictures = await db.Attachments
            .Where(a => a.OwnerType == AttachmentOwnerType.BomNode && a.OwnerId == node.Id && a.Kind == AttachmentKind.Image)
            .ToListAsync(cancellationToken);
        node.ClearImage();
        db.Attachments.RemoveRange(pictures);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return node.ToResponse(tree, await NodeMaterials.LoadAsync(db, node, cancellationToken), await BomNodeOwners.NameAsync(db, node, cancellationToken), await NodeVersionInfos.LoadAsync(db, node, cancellationToken));
    }
}
