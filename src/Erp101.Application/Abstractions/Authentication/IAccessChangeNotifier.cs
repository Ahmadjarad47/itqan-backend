namespace Erp101.Application.Abstractions.Authentication;

/// <summary>Told when an employee's access changed, so open live connections do not keep the old one.</summary>
public interface IAccessChangeNotifier
{
    Task AccessChangedAsync(Guid employeeId);
}
