using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeVersion;

internal sealed class UpdateNodeVersionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateNodeVersionCommand, NodeVersionResponse>
{
    public async ValueTask<Result<NodeVersionResponse>> Handle(UpdateNodeVersionCommand command, CancellationToken cancellationToken)
    {
        if (await VersionLoader.ProjectOfAsync(db, command.Id, cancellationToken) is not { } projectId)
        {
            return VersioningErrors.VersionNotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, projectId, cancellationToken);
        var version = versioning.Version(command.Id)!;
        if (!version.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        if (command.MaterialId is { } materialId && !await db.Materials.AnyAsync(m => m.Id == materialId, cancellationToken))
        {
            return VersioningErrors.MaterialNotFound;
        }

        version.Update(command.Description, command.MaterialId);
        if (command.Retired && !version.Retired)
        {
            if (versioning.ActiveVersions(version.NodeId).Count <= 1 && versioning.Node(version.NodeId)!.IsVariable)
            {
                return VersioningErrors.LastVersion;
            }

            version.Retire();
        }
        else if (!command.Retired && version.Retired)
        {
            version.Restore();
        }

        versioning.Node(version.NodeId)!.EnsureCurrentVersion(versioning.Versions); // spec 19, K1
        var impacts = versioning.ImpactsOf(version.NodeId).ToList();
        var verified = versioning.Verify(impacts); // C8: retiring or restoring must not break the coverage
        if (verified.IsFailure)
        {
            return verified.Error;
        }

        impacts.ForEach(i => i.TouchMatrix());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var used = await NodeVersionUsage.UsedAsync(db, [version.Id], cancellationToken);
        return version.ToResponse(versioning.Nodes[version.NodeId].Code, used.Contains(version.Id), versioning.Nodes[version.NodeId].CurrentVersionId == version.Id);
    }
}
