using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.System.Maintenance.Queries.GetMaintenanceStatus;

/// <summary>B9: anonymous, answered even during a restore. Shows whether the system is in maintenance and how the last restore ended.</summary>
public sealed record GetMaintenanceStatusQuery : IQuery<MaintenanceStatus>;
