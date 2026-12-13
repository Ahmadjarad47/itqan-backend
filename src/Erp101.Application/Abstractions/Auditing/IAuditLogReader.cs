using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Abstractions.Auditing;

/// <summary>Reads <c>public.audit_log</c>, which lives outside the domain model (written by the save interceptor).</summary>
public interface IAuditLogReader
{
    /// <summary>One page of the rows matching the filters, newest first, and how many match.</summary>
    Task<PagedList<AuditLogItem>> SearchAsync(AuditLogSearch search, PageRequest page, CancellationToken cancellationToken);
}
