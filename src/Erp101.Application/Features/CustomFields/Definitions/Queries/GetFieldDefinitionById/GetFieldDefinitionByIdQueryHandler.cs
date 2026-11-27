using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.CustomFields.Definitions.Queries.GetFieldDefinitionById;

internal sealed class GetFieldDefinitionByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetFieldDefinitionByIdQuery, FieldDefinitionResponse>
{
    public async ValueTask<Result<FieldDefinitionResponse>> Handle(GetFieldDefinitionByIdQuery query, CancellationToken cancellationToken)
    {
        var definition = await db.FieldDefinitions.AsNoTracking().SingleOrDefaultAsync(d => d.Id == query.Id, cancellationToken);
        return definition is null ? CustomFieldErrors.NotFound : definition.ToResponse();
    }
}
