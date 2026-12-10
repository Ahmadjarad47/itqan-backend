using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Versioning.Commands.DeleteNodeVersion;

internal sealed class DeleteNodeVersionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteNodeVersionCommand>
{
    public async ValueTask<Result> Handle(DeleteNodeVersionCommand command, CancellationToken cancellationToken)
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

        if ((await NodeVersionUsage.UsedAsync(db, [version.Id], cancellationToken)).Count > 0)
        {
            return VersioningErrors.VersionInUse; // C3
        }

        if (!version.Retired && versioning.ActiveVersions(version.NodeId).Count <= 1 && versioning.Node(version.NodeId)!.IsVariable)
        {
            return VersioningErrors.LastVersion;
        }

        var impacts = versioning.ImpactsOf(version.NodeId).ToList();
        versioning.RemoveLinks(db, versioning.Links.Where(l => l.InfluencerVersionId == version.Id || l.AffectedVersionId == version.Id));
        versioning.Versions.Remove(version);
        db.NodeVersions.Remove(version);
        versioning.Node(version.NodeId)!.EnsureCurrentVersion(versioning.Versions); // spec 19, K1
        var verified = versioning.Verify(impacts);
        if (verified.IsFailure)
        {
            return verified;
        }

        impacts.ForEach(i => i.TouchMatrix());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
