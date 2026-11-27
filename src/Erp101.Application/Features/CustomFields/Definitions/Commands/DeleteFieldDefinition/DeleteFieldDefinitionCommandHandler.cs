using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.DeleteFieldDefinition;

internal sealed class DeleteFieldDefinitionCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteFieldDefinitionCommand>
{
    public async ValueTask<Result> Handle(DeleteFieldDefinitionCommand command, CancellationToken cancellationToken)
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

        db.FieldDefinitions.Remove(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
