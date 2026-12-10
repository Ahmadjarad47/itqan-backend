using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeVersion;

internal sealed class CreateNodeVersionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateNodeVersionCommand, NodeVersionResponse>
{
    public async ValueTask<Result<NodeVersionResponse>> Handle(CreateNodeVersionCommand command, CancellationToken cancellationToken)
    {
        var projectId = await db.BomNodes.Where(n => n.Id == command.NodeId).Select(n => (Guid?)n.ProjectId).SingleOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return BomNodeErrors.NotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, projectId.Value, cancellationToken);
        var node = versioning.Node(command.NodeId)!;
        if (!node.IsVariable)
        {
            return VersioningErrors.NotVariable; // C1
        }

        if (command.MaterialId is { } materialId && !await db.Materials.AnyAsync(m => m.Id == materialId, cancellationToken))
        {
            return VersioningErrors.MaterialNotFound;
        }

        var version = versioning.AddVersion(db, node.Id, command.Description, command.MaterialId);
        var linked = versioning.LinkNewVersion(db, version, command.Compatibility);
        if (linked.IsFailure)
        {
            return linked.Error;
        }

        node.EnsureCurrentVersion(versioning.Versions); // spec 19, K1
        var verified = versioning.Verify(versioning.ImpactsOf(node.Id)); // C7
        if (verified.IsFailure)
        {
            return verified.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return version.ToResponse(node.Code, used: false, current: node.CurrentVersionId == version.Id);
    }
}
