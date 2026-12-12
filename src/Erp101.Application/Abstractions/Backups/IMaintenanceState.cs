namespace Erp101.Application.Abstractions.Backups;

/// <summary>B9: whether the system is in maintenance (a restore is running) and how the last one ended.</summary>
public interface IMaintenanceState
{
    Task<MaintenanceStatus> GetAsync(CancellationToken cancellationToken);
}
