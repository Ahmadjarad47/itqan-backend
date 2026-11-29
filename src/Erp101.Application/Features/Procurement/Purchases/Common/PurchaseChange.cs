using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>
/// The shared shape of every change to a request: load it with its children, check the client's version, run the change,
/// save, and answer with the whole request. A failed change saves nothing.
/// </summary>
internal static class PurchaseChange
{
    public static async ValueTask<Result<PurchaseResponse>> ApplyAsync(
        IApplicationDbContext db,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        Guid id,
        uint expectedVersion,
        Func<PurchaseRequest, DateOnly, ValueTask<Result>> change,
        CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(
            token => RunAsync(db, unitOfWork, time, id, expectedVersion, change, token), cancellationToken);

    private static async Task<Result<PurchaseResponse>> RunAsync(
        IApplicationDbContext db,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        Guid id,
        uint expectedVersion,
        Func<PurchaseRequest, DateOnly, ValueTask<Result>> change,
        CancellationToken cancellationToken)
    {
        var purchase = await PurchaseLoader.LoadAsync(db, id, forChange: true, cancellationToken);
        if (purchase is null)
        {
            return PurchaseErrors.NotFound;
        }

        if (!purchase.HasVersion(expectedVersion))
        {
            return Error.StaleVersion;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var changed = await change(purchase, today);
        if (changed.IsFailure)
        {
            return changed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await PurchaseView.BuildAsync(db, purchase, today, cancellationToken);
    }
}
