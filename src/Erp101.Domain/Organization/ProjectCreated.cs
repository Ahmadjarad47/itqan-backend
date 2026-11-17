using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>Raised when a project is created (for later parts, e.g. notifications). The BOM root is created with the project itself.</summary>
public sealed record ProjectCreated(Guid ProjectId) : DomainEvent;
