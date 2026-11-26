using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Suppliers.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Suppliers.Commands.UpdateSupplier;

internal sealed class UpdateSupplierCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateSupplierCommand, SupplierResponse>
{
    public async ValueTask<Result<SupplierResponse>> Handle(UpdateSupplierCommand command, CancellationToken cancellationToken)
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

        var name = command.Name.Trim();
        if (await db.Suppliers.AnyAsync(s => s.Name == name && s.Id != supplier.Id, cancellationToken))
        {
            return SupplierErrors.NameTaken;
        }

        supplier.Update(name, command.Category, command.Rating, command.ContactPerson, command.Phone, command.Email, command.City);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return supplier.ToResponse();
    }
}
