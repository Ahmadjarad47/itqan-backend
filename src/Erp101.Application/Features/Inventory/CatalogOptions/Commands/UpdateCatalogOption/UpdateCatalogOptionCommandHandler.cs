using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.CatalogOptions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.UpdateCatalogOption;

internal sealed class UpdateCatalogOptionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateCatalogOptionCommand, CatalogOptionResponse>
{
    public async ValueTask<Result<CatalogOptionResponse>> Handle(UpdateCatalogOptionCommand command, CancellationToken cancellationToken)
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

        var code = command.Code.Trim().ToUpperInvariant();
        if (await db.CatalogOptions.AnyAsync(o => o.List == option.List && o.Code == code && o.Id != option.Id, cancellationToken))
        {
            return CatalogOptionErrors.CodeTaken;
        }

        option.Update(command.Name, code);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var used = await db.Materials.CountAsync(m => m.CategoryId == option.Id || m.NatureId == option.Id, cancellationToken);
        return new CatalogOptionResponse(option.Id, option.List, option.Name, option.Code, used, option.Version);
    }
}
