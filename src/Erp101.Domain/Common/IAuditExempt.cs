namespace Erp101.Domain.Common;

/// <summary>
/// An <see cref="Entity"/> left out of <c>audit_log</c> because it is already a history of its own, or is derived from rows that
/// are audited. Every other entity is audited, so a new child type is covered without anyone remembering to add it.
/// </summary>
public interface IAuditExempt;
