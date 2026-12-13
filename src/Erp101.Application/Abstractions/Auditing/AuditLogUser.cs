namespace Erp101.Application.Abstractions.Auditing;

/// <summary>Who made a change; the name is empty when the employee no longer exists.</summary>
public sealed record AuditLogUser(Guid Id, string Name);
