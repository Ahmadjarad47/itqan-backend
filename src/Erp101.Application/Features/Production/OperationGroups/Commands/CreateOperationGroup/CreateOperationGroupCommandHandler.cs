using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.OperationGroups.Common;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.CreateOperationGroup;

internal sealed class CreateOperationGroupCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateOperationGroupCommand, OperationGroupResponse>
{
    public async ValueTask<Result<OperationGroupResponse>> Handle(CreateOperationGroupCommand command, CancellationToken cancellationToken)
    {
        var route = await RouteLoader.ForNodeAsync(db, command.NodeId, forChange: true, cancellationToken);
        if (route is null)
        {
            return BomNodeErrors.NotFound;
        }

        var allowed = Erp101.Domain.Production.OperationGroups.CanGroup(route.Route, command.OperationIds); // L10
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        var group = OperationGroup.Create(route.Node.Id, command.UnitCost);
        db.OperationGroups.Add(group);
        foreach (var operation in route.Route.Where(o => command.OperationIds.Contains(o.Id)))
        {
            operation.SetGroup(group.Id);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return group.ToResponse(route.Route);
    }
}
