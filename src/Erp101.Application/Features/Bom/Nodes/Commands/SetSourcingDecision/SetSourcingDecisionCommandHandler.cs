using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetSourcingDecision;

internal sealed class SetSourcingDecisionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<SetSourcingDecisionCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(SetSourcingDecisionCommand command, CancellationToken cancellationToken)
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

        node.Decide(command.Decision, command.PurchaseUnitPrice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return node.ToResponse(tree, await NodeMaterials.LoadAsync(db, node, cancellationToken));
    }
}
