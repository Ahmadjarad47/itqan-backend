using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeImpact;

internal sealed class CreateNodeImpactCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateNodeImpactCommand, NodeImpactResponse>
{
    public async ValueTask<Result<NodeImpactResponse>> Handle(CreateNodeImpactCommand command, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == command.ProjectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, command.ProjectId, cancellationToken);
        if (versioning.Node(command.InfluencerNodeId) is not { CanInfluence: true }
            || versioning.Node(command.AffectedNodeId) is not { CanBeAffected: true })
        {
            return VersioningErrors.InvalidRoles; // C4
        }

        if (versioning.Impacts.Exists(i => i.InfluencerNodeId == command.InfluencerNodeId && i.AffectedNodeId == command.AffectedNodeId))
        {
            return VersioningErrors.ImpactExists;
        }

        if (versioning.Drives(command.AffectedNodeId, command.InfluencerNodeId))
        {
            return VersioningErrors.Cycle; // C4: a node that is both may sit in a chain, never in a loop
        }

        var impact = NodeImpact.Create(command.ProjectId, command.InfluencerNodeId, command.AffectedNodeId, command.Description);
        versioning.Impacts.Add(impact);
        db.NodeImpacts.Add(impact);
        var added = versioning.AddPairs(db, impact, command.Pairs ?? []);
        if (added.IsFailure)
        {
            return added.Error;
        }

        var verified = versioning.Verify([impact]); // C8: two variable components need their whole matrix
        if (verified.IsFailure)
        {
            return verified.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return impact.ToResponse(versioning);
    }
}
