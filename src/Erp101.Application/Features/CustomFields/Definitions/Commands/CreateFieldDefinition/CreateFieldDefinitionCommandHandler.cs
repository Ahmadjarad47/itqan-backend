using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.CreateFieldDefinition;

internal sealed class CreateFieldDefinitionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateFieldDefinitionCommand, FieldDefinitionResponse>
{
    public async ValueTask<Result<FieldDefinitionResponse>> Handle(CreateFieldDefinitionCommand command, CancellationToken cancellationToken)
    {
        var label = command.Label.Trim();
        if (await db.FieldDefinitions.AnyAsync(d => d.Entity == command.Entity && d.Label == label, cancellationToken))
        {
            return CustomFieldErrors.LabelTaken; // F1
        }

        var last = await db.FieldDefinitions.Where(d => d.Entity == command.Entity).MaxAsync(d => (int?)d.Position, cancellationToken) ?? 0;
        var created = FieldDefinition.Create(
            command.Entity,
            command.Type,
            new FieldDefinitionData(label, command.Required, command.Options, command.Placeholder, command.Unit, command.Active, command.ShowInList),
            last + 1); // F2
        if (created.IsFailure)
        {
            return created.Error;
        }

        db.FieldDefinitions.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return created.Value.ToResponse();
    }
}
