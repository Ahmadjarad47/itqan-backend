using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.CustomFields.Definitions.Queries.GetFieldDefinitions;

internal sealed class GetFieldDefinitionsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetFieldDefinitionsQuery, IReadOnlyList<FieldDefinitionResponse>>
{
    public async ValueTask<Result<IReadOnlyList<FieldDefinitionResponse>>> Handle(GetFieldDefinitionsQuery query, CancellationToken cancellationToken)
    {
        var definitions = db.FieldDefinitions.AsNoTracking().Where(d => (query.Entity == null || d.Entity == query.Entity) && (!query.ActiveOnly || d.Active));
        var rows = await definitions.OrderBy(d => d.Entity).ThenBy(d => d.Position).ToListAsync(cancellationToken);
        return rows.Select(d => d.ToResponse()).ToList();
    }
}
