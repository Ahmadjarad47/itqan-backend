using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.DeleteCatalogOption;

internal sealed class DeleteCatalogOptionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteCatalogOptionCommand>
{
    public async ValueTask<Result> Handle(DeleteCatalogOptionCommand command, CancellationToken cancellationToken)
    {
        var option = await db.CatalogOptions.SingleOrDefaultAsync(o => o.Id == command.Id, cancellationToken);
        if (option is null)
        {
            return CatalogOptionErrors.NotFound;
        }

        if (!option.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var used = await db.Materials.CountAsync(m => m.CategoryId == option.Id || m.NatureId == option.Id, cancellationToken);
        if (used > 0)
        {
            return CatalogOptionErrors.InUse(used); // W6
        }

        db.CatalogOptions.Remove(option);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
