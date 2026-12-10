using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Commands.SetNodeClassification;

internal sealed class SetNodeClassificationCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<SetNodeClassificationCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(SetNodeClassificationCommand command, CancellationToken cancellationToken)
    {
        var projectId = await db.BomNodes.Where(n => n.Id == command.Id).Select(n => (Guid?)n.ProjectId).SingleOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return BomNodeErrors.NotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, projectId.Value, cancellationToken);
        var node = versioning.Node(command.Id)!;
        if (!node.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        // C4: the role may change (influencer to both, both to affected, ...) as long as every relation the node has still fits it.
        var canInfluence = command.InfluenceRole is InfluenceRole.Influencer or InfluenceRole.Both;
        var canBeAffected = command.InfluenceRole is InfluenceRole.Affected or InfluenceRole.Both;
        if (versioning.Impacts.Exists(i => (i.InfluencerNodeId == node.Id && !canInfluence) || (i.AffectedNodeId == node.Id && !canBeAffected)))
        {
            return VersioningErrors.HasImpacts;
        }

        var wasVariable = node.IsVariable;
        var willBeVariable = command.Variability == NodeVariability.Variable;
        var active = versioning.ActiveVersions(node.Id);
        if (wasVariable && !willBeVariable)
        {
            var own = versioning.Versions.Where(v => v.NodeId == node.Id).Select(v => v.Id).ToList();
            var used = await NodeVersionUsage.UsedAsync(db, own, cancellationToken);
            if (active.Count > 1 || used.Count > 0)
            {
                return VersioningErrors.HasVersions; // C2
            }

            foreach (var version in active)
            {
                version.Retire();
            }
        }

        node.Classify(command.Variability, command.Criteria, command.Note, command.InfluenceRole);
        if (!wasVariable && willBeVariable)
        {
            var first = versioning.Versions.Where(v => v.NodeId == node.Id).OrderByDescending(v => v.Number).FirstOrDefault();
            if (first is null)
            {
                first = versioning.AddVersion(db, node.Id, string.Empty, materialId: null); // C1: v1
            }
            else
            {
                first.Restore();
            }

            var linked = versioning.LinkNewVersion(db, first, command.Compatibility);
            if (linked.IsFailure)
            {
                return linked.Error;
            }
        }

        node.EnsureCurrentVersion(versioning.Versions); // spec 19, K1

        var verified = versioning.Verify(versioning.ImpactsOf(node.Id));
        if (verified.IsFailure)
        {
            return verified.Error; // C6, C8
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var (loaded, tree) = await BomNodeLoader.LoadWithTreeAsync(db, node.Id, forChange: false, cancellationToken);
        var saved = loaded!;
        return saved.ToResponse(tree, await NodeMaterials.LoadAsync(db, saved, cancellationToken), await BomNodeOwners.NameAsync(db, saved, cancellationToken), await NodeVersionInfos.LoadAsync(db, saved, cancellationToken));
    }
}
