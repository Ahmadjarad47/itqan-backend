using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetNodeImage;

internal sealed class GetNodeImageQueryHandler(IApplicationDbContext db, IFileStorage storage) : IQueryHandler<GetNodeImageQuery, NodeImage>
{
    public async ValueTask<Result<NodeImage>> Handle(GetNodeImageQuery query, CancellationToken cancellationToken)
    {
        var node = await db.BomNodes.AsNoTracking().Where(n => n.Id == query.NodeId).Select(n => new { n.ImageId }).SingleOrDefaultAsync(cancellationToken);
        if (node is null)
        {
            return BomNodeErrors.NotFound;
        }

        if (node.ImageId is not { } imageId)
        {
            return BomNodeErrors.ImageNotFound;
        }

        var picture = await db.Attachments.AsNoTracking()
            .Where(a => a.Id == imageId)
            .Select(a => new { a.StorageKey, a.ContentType, a.Size })
            .SingleOrDefaultAsync(cancellationToken);
        if (picture is null)
        {
            return BomNodeErrors.ImageNotFound;
        }

        var contentType = AttachmentRules.CanonicalImageType(picture.ContentType) ?? AttachmentRules.GenericContentType;
        if (query.CachedImageIds.Contains(imageId))
        {
            return new NodeImage(imageId, contentType, picture.Size, null);
        }

        var opened = await storage.OpenReadAsync(picture.StorageKey, cancellationToken);
        return opened.IsFailure ? opened.Error : new NodeImage(imageId, contentType, picture.Size, opened.Value);
    }
}
