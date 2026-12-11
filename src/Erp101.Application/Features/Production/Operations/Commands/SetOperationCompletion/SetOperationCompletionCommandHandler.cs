using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.SetOperationCompletion;

/// <summary>
/// R7, and spec 05b P3–P5: the first completion takes the consumables from stock (see <see cref="OperationCompletion"/>).
/// If one card is short, nothing is saved (P4).
/// </summary>
internal sealed class SetOperationCompletionCommandHandler(
    IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<SetOperationCompletionCommand, OperationResponse>
{
    // A transaction: completing may consume stock, which takes the cards' locks (StockLoader).
    public async ValueTask<Result<OperationResponse>> Handle(SetOperationCompletionCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<OperationResponse>> RunAsync(SetOperationCompletionCommand command, CancellationToken cancellationToken)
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

        var showAmounts = user.UserId is { } caller
            && (await access.GetAsync(caller, cancellationToken))?.Has(Permissions.InventoryView) == true;
        var completed = await OperationCompletion.SetCompletedAsync(
            db, locks, operation, route.LotSize, command.Completed, command.ActualFinish, time.GetUtcNow(), showAmounts, cancellationToken);
        if (completed.IsFailure)
        {
            return completed.Error; // P4: the operation stays not completed (nothing is saved)
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return operation.ToResponse(route.LotSize);
    }
}
