using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeImpact;

internal sealed class UpdateNodeImpactCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateNodeImpactCommand, NodeImpactResponse>
{
    public async ValueTask<Result<NodeImpactResponse>> Handle(UpdateNodeImpactCommand command, CancellationToken cancellationToken)
    {
        var projectId = await db.NodeImpacts.Where(i => i.Id == command.Id).Select(i => (Guid?)i.ProjectId).SingleOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return VersioningErrors.ImpactNotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, projectId.Value, cancellationToken);
        var impact = versioning.Impacts.Single(i => i.Id == command.Id);
        if (!impact.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        impact.Update(command.Description);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return impact.ToResponse(versioning);
    }
}
