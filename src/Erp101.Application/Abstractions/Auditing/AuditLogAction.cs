namespace Erp101.Application.Abstractions.Auditing;

/// <summary>What happened to a record in <c>audit_log</c>. A soft delete is recorded as <see cref="Delete"/>.</summary>
public enum AuditLogAction
{
    Insert = 0,
    Update = 1,
    Delete = 2,
}
