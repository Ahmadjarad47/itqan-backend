using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>Raised when a project is created. Part 03 handles it to create the project's level 0 BOM node.</summary>
public sealed record ProjectCreated(Guid ProjectId) : DomainEvent;
