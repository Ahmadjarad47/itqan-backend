using Erp101.Application.Abstractions.Auditing;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.System.AuditLog.Queries.GetAuditLog;

internal sealed class GetAuditLogQueryHandler(IAuditLogReader reader) : IQueryHandler<GetAuditLogQuery, PagedList<AuditLogItem>>
{
    public async ValueTask<Result<PagedList<AuditLogItem>>> Handle(GetAuditLogQuery query, CancellationToken cancellationToken) =>
        await reader.SearchAsync(query.Search, query.Page, cancellationToken);
}
