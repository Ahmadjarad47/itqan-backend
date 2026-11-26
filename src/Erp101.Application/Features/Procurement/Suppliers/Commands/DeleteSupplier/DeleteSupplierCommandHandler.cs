using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Suppliers.Commands.DeleteSupplier;

internal sealed class DeleteSupplierCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteSupplierCommand>
{
    public async ValueTask<Result> Handle(DeleteSupplierCommand command, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.SingleOrDefaultAsync(s => s.Id == command.Id, cancellationToken);
        if (supplier is null)
        {
            return SupplierErrors.NotFound;
        }

        if (!supplier.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var inUse = await db.PurchaseRequests.AnyAsync(
            p => p.SupplierId == supplier.Id || p.Contacts.Any(c => c.SupplierId == supplier.Id) || p.Quotes.Any(q => q.SupplierId == supplier.Id),
            cancellationToken);
        if (inUse)
        {
            return SupplierErrors.InUse; // R13
        }

        db.Suppliers.Remove(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
