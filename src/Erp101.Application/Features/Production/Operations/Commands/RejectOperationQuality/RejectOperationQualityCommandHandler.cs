using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.RejectOperationQuality;

internal sealed class RejectOperationQualityCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<RejectOperationQualityCommand, OperationResponse>
{
    public async ValueTask<Result<OperationResponse>> Handle(RejectOperationQualityCommand command, CancellationToken cancellationToken)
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

        if (!Routing.IsValidReworkTarget(route.Route, operation, command.ReworkSequence))
        {
            return OperationErrors.InvalidReworkTarget; // R9
        }

        operation.RejectQuality(command.ReworkSequence, command.Note);
        foreach (var reopened in Routing.ReworkScope(route.Route, operation, command.ReworkSequence))
        {
            reopened.SendBackForRework();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return operation.ToResponse(route.LotSize);
    }
}
