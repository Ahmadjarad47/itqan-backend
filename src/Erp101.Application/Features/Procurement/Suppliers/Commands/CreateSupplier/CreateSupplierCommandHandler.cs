using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Suppliers.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Suppliers.Commands.CreateSupplier;

internal sealed class CreateSupplierCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateSupplierCommand, SupplierResponse>
{
    public async ValueTask<Result<SupplierResponse>> Handle(CreateSupplierCommand command, CancellationToken cancellationToken)
    {
        var name = command.Name.Trim();
        if (await db.Suppliers.AnyAsync(s => s.Name == name, cancellationToken))
        {
            return SupplierErrors.NameTaken;
        }

        var supplier = Supplier.Create(name, command.Category, command.Rating, command.ContactPerson, command.Phone, command.Email, command.City);
        db.Suppliers.Add(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return supplier.ToResponse();
    }
}
