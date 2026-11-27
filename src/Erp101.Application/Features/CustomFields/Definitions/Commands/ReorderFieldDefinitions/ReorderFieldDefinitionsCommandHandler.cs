using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.ReorderFieldDefinitions;

internal sealed class ReorderFieldDefinitionsCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<ReorderFieldDefinitionsCommand, IReadOnlyList<FieldDefinitionResponse>>
{
    public async ValueTask<Result<IReadOnlyList<FieldDefinitionResponse>>> Handle(ReorderFieldDefinitionsCommand command, CancellationToken cancellationToken)
    {
        var definitions = await db.FieldDefinitions.Where(d => d.Entity == command.Entity).ToListAsync(cancellationToken);
        var ids = command.Ids.ToHashSet();
        if (ids.Count != command.Ids.Count || ids.Count != definitions.Count || !definitions.All(d => ids.Contains(d.Id)))
        {
            return CustomFieldErrors.InvalidOrder; // F2
        }

        var byId = definitions.ToDictionary(d => d.Id);
        for (var i = 0; i < command.Ids.Count; i++)
        {
            byId[command.Ids[i]].MoveTo(i + 1);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return definitions.OrderBy(d => d.Position).Select(d => d.ToResponse()).ToList();
    }
}
