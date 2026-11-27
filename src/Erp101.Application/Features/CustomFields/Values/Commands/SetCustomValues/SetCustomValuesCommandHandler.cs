using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Values.Common;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Values.Commands.SetCustomValues;

internal sealed class SetCustomValuesCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IUserContext user, IAccessService access)
    : ICommandHandler<SetCustomValuesCommand, CustomValuesResponse>
{
    public async ValueTask<Result<CustomValuesResponse>> Handle(SetCustomValuesCommand command, CancellationToken cancellationToken)
    {
        var allowed = await CustomizableRecords.RequireAsync(user, access, CustomizableRecords.EditPermission(command.Entity), cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        var record = await CustomizableRecords.LoadAsync(db, command.Entity, command.Id, forChange: true, cancellationToken);
        if (record is null)
        {
            return CustomFieldErrors.RecordNotFound;
        }

        if (!record.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion; // F8
        }

        var definitions = await CustomizableRecords.DefinitionsAsync(db, command.Entity, cancellationToken);
        var saved = CustomFieldValues.Save(definitions, record.CustomFields, command.Values); // F5 to F7
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        record.SetCustomFields(saved.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CustomValuesResponse(record.CustomFields, CustomFieldValues.Missing(definitions, record.CustomFields), record.Version);
    }
}
