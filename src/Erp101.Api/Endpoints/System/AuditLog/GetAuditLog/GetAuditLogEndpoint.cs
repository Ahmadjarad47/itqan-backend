using Erp101.Api.Infrastructure;
using Erp101.Application.Abstractions.Auditing;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.System.AuditLog.Queries.GetAuditLog;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.System.AuditLog.GetAuditLog;

internal sealed class GetAuditLogEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("system/audit-log", async (
                    ISender sender,
                    CancellationToken ct,
                    string? entity = null,
                    string? action = null,
                    Guid? userId = null,
                    Guid? entityId = null,
                    DateTimeOffset? from = null,
                    DateTimeOffset? to = null,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var parsedAction = KebabCaseEnum.ParseQuery<AuditLogAction>(action, nameof(action), out var problem);
                return problem
                    ?? (await sender.Send(
                            new GetAuditLogQuery(new AuditLogSearch(entity, parsedAction, userId, entityId, from, to), new PageRequest(page, pageSize)),
                            ct))
                        .ToHttpResult();
            })
            .RequireAuthorization(Permissions.AdminAudit)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(SystemTags.AuditLog)
            .WithSummary("سجل العمليات")
            .WithDescription("كل إضافة وتعديل وحذف على أي سجل، من الأحدث، مع الترقيم. "
                + "{ items: [{ id, at, entity (schema.table), entityId, action (insert | update | delete), user { id, name } | null, recordName, before, after }], page, pageSize, total }. "
                + "before/after: قيم الأعمدة (التعديل يحمل الأعمدة المتغيرة فقط). "
                + "التصفية: entity، action، userId، entityId، from (شامل)، to (غير شامل). يتطلب admin.audit.");
}
