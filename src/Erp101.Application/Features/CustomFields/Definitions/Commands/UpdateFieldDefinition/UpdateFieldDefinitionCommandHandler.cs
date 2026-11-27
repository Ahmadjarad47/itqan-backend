using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.UpdateFieldDefinition;

internal sealed class UpdateFieldDefinitionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateFieldDefinitionCommand, FieldDefinitionResponse>
{
    public async ValueTask<Result<FieldDefinitionResponse>> Handle(UpdateFieldDefinitionCommand command, CancellationToken cancellationToken)
    {
        var definition = await db.FieldDefinitions.SingleOrDefaultAsync(d => d.Id == command.Id, cancellationToken);
        if (definition is null)
        {
            return CustomFieldErrors.NotFound;
        }

        if (!definition.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var label = command.Label.Trim();
        if (await db.FieldDefinitions.AnyAsync(d => d.Entity == definition.Entity && d.Label == label && d.Id != definition.Id, cancellationToken))
        {
            return CustomFieldErrors.LabelTaken; // F1
        }

        var updated = definition.Update(new FieldDefinitionData(label, command.Required, command.Options, command.Placeholder, command.Unit, command.Active, command.ShowInList));
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return definition.ToResponse();
    }
}
