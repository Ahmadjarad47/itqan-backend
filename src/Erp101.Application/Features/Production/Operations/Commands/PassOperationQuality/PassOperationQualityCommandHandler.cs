using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.PassOperationQuality;

internal sealed class PassOperationQualityCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<PassOperationQualityCommand, OperationResponse>
{
    public async ValueTask<Result<OperationResponse>> Handle(PassOperationQualityCommand command, CancellationToken cancellationToken)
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

        operation.PassQuality();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return operation.ToResponse(route.LotSize);
    }
}
