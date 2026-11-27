using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Values.Common;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Values.Queries.GetCustomValues;

internal sealed class GetCustomValuesQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetCustomValuesQuery, CustomValuesResponse>
{
    public async ValueTask<Result<CustomValuesResponse>> Handle(GetCustomValuesQuery query, CancellationToken cancellationToken)
    {
        var allowed = await CustomizableRecords.RequireAsync(user, access, CustomizableRecords.ViewPermission(query.Entity), cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        var record = await CustomizableRecords.LoadAsync(db, query.Entity, query.Id, forChange: false, cancellationToken);
        if (record is null)
        {
            return CustomFieldErrors.RecordNotFound;
        }

        var definitions = await CustomizableRecords.DefinitionsAsync(db, query.Entity, cancellationToken);
        return new CustomValuesResponse(record.CustomFields, CustomFieldValues.Missing(definitions, record.CustomFields), record.Version);
    }
}
