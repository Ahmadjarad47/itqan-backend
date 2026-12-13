namespace Erp101.Application.Abstractions.Auditing;

/// <summary>
/// The filters of the audit log. <paramref name="Entity"/> is the schema-qualified table (e.g. <c>people.employees</c>);
/// <paramref name="From"/> is inclusive and <paramref name="To"/> exclusive.
/// </summary>
public sealed record AuditLogSearch(
    string? Entity,
    AuditLogAction? Action,
    Guid? UserId,
    Guid? EntityId,
    DateTimeOffset? From,
    DateTimeOffset? To);
