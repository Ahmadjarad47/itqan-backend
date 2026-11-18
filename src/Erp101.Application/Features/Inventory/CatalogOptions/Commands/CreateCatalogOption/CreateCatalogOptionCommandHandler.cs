using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.CatalogOptions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Commands.CreateCatalogOption;

internal sealed class CreateCatalogOptionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateCatalogOptionCommand, CatalogOptionResponse>
{
    public async ValueTask<Result<CatalogOptionResponse>> Handle(CreateCatalogOptionCommand command, CancellationToken cancellationToken)
    {
        var code = command.Code.Trim().ToUpperInvariant();
        if (await db.CatalogOptions.AnyAsync(o => o.List == command.List && o.Code == code, cancellationToken))
        {
            return CatalogOptionErrors.CodeTaken;
        }

        var option = CatalogOption.Create(command.List, command.Name, code);
        db.CatalogOptions.Add(option);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CatalogOptionResponse(option.Id, option.List, option.Name, option.Code, 0, option.Version);
    }
}
