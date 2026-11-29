using Erp101.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace Erp101.Domain.People;

/// <summary>
/// An employee of the factory, and the user who signs in: one table, <c>people.employees</c>.
/// It is the ASP.NET Core Identity user, so password hash, lockout and security stamp come from
/// <see cref="IdentityUser{TKey}"/>. Because it cannot also inherit <see cref="Entity"/>, it carries
/// its own <see cref="Version"/> (PostgreSQL <c>xmin</c>) and audit stamps.
/// Employees are never deleted, only deactivated (R9).
/// </summary>
public sealed class Employee : IdentityUser<Guid>, IAuditable
{
    public const int NameMaxLength = 100;
    public const int TitleMaxLength = 100;
    public const int EmailMaxLength = 256;

    private Employee() { }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Job title (e.g. "لحّام MIG").</summary>
    public string Title { get; private set; } = string.Empty;

    public Guid DepartmentId { get; private set; }

    public Guid RoleId { get; private set; }

    public bool IsActive { get; private set; } = true;

    /// <summary>Set when an administrator chose the password; cleared once the employee picks their own.</summary>
    public bool MustChangePassword { get; private set; }

    /// <summary>Concurrency token (PostgreSQL <c>xmin</c>), exposed as the ETag.</summary>
    public uint Version { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid? CreatedBy { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public Guid? UpdatedBy { get; private set; }

    /// <summary><c>normalizedEmail</c> is Identity's normalized form, from <c>UserManager.NormalizeEmail</c>.</summary>
    public static Employee Create(string name, string title, string email, string normalizedEmail, Guid departmentId, Guid roleId, Guid? id = null)
    {
        var employee = new Employee
        {
            Id = id ?? Guid.CreateVersion7(),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            LockoutEnabled = true,
        };
        employee.UpdateProfile(name, title, email, normalizedEmail, departmentId);
        employee.RoleId = roleId;
        return employee;
    }

    public bool HasVersion(uint expected) => Version == expected;

    /// <summary>The email is also the sign-in name.</summary>
    public void UpdateProfile(string name, string title, string email, string normalizedEmail, Guid departmentId)
    {
        Name = name.Trim();
        Title = title.Trim();
        Email = email.Trim();
        UserName = Email;
        NormalizedEmail = normalizedEmail;
        NormalizedUserName = normalizedEmail;
        DepartmentId = departmentId;
    }

    /// <summary>
    /// R4: changing the role or deactivating must not leave the system without an active administrator.
    /// </summary>
    /// <param name="isAdministratorNow">This employee's current role is the administrator role.</param>
    /// <param name="staysAdministrator">After the change, their role is still the administrator role.</param>
    /// <param name="staysActive">After the change, the employee is still active.</param>
    /// <param name="otherActiveAdministrators">Active administrators other than this employee.</param>
    public Result EnsureNotLastAdministrator(bool isAdministratorNow, bool staysAdministrator, bool staysActive, int otherActiveAdministrators) =>
        IsActive && isAdministratorNow && !(staysAdministrator && staysActive) && otherActiveAdministrators == 0
            ? EmployeeErrors.LastActiveAdministrator
            : Result.Success();

    public void ChangeRole(Guid roleId) => RoleId = roleId;

    /// <summary>Activating and deactivating both change the stamp, so no token issued before either one works after it.</summary>
    public void Activate()
    {
        IsActive = true;
        SecurityStamp = Guid.NewGuid().ToString("N");
    }

    /// <summary>R5 (not yourself) is checked here; R4 with <see cref="EnsureNotLastAdministrator"/>.</summary>
    public Result Deactivate(Guid? currentUserId)
    {
        if (currentUserId == Id)
        {
            return EmployeeErrors.CannotDeactivateSelf;
        }

        IsActive = false;
        SecurityStamp = Guid.NewGuid().ToString("N");
        return Result.Success();
    }

    public void PasswordSetByAdministrator() => MustChangePassword = true;

    public void PasswordChangedByOwner() => MustChangePassword = false;

    public void SetCreated(DateTimeOffset at, Guid? by)
    {
        CreatedAt = at;
        CreatedBy = by;
    }

    public void SetUpdated(DateTimeOffset at, Guid? by)
    {
        UpdatedAt = at;
        UpdatedBy = by;
    }
}
