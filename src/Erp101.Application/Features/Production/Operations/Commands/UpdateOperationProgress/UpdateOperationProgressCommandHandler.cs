using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.UpdateOperationProgress;

internal sealed class UpdateOperationProgressCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateOperationProgressCommand, OperationResponse>
{
    public async ValueTask<Result<OperationResponse>> Handle(UpdateOperationProgressCommand command, CancellationToken cancellationToken)
    {
        var (operation, route) = await RouteLoader.ForOperationAsync(db, command.Id, forChange: true, cancellationToken);
        if (operation is null || route is null)
        {
            return OperationErrors.NotFound;
        }

        if (!operation.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        operation.UpdateProgress(
            command.ProgressMode, command.ProgressPercent, command.CompletedQuantity, command.ActualHours, command.OnTime, command.DelayReason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return operation.ToResponse(route.LotSize);
    }
}
