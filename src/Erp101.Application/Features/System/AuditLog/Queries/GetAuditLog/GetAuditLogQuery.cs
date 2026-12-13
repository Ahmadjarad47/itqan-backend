using Erp101.Application.Abstractions.Auditing;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.System.AuditLog.Queries.GetAuditLog;

/// <summary>Every insert, update and delete of every record, newest first, filtered and a page at a time.</summary>
public sealed record GetAuditLogQuery(AuditLogSearch Search, PageRequest Page) : IQuery<PagedList<AuditLogItem>>;
