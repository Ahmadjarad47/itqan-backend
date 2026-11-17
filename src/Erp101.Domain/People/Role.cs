using System.Text.RegularExpressions;
using Erp101.Domain.Common;

namespace Erp101.Domain.People;

/// <summary>
/// A job role carrying a set of <see cref="Permissions"/>. Every employee has exactly one role.
/// The single administrator role always has every permission and its set cannot be edited (R1);
/// built-in (system) roles cannot be deleted (R2).
/// </summary>
public sealed partial class Role : AuditableEntity
{
    public const int NameMaxLength = 60;
    public const int DescriptionMaxLength = 300;

    private Role() { }

    private Role(Guid id) : base(id) { }

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    /// <summary>Display color, <c>#RRGGBB</c>.</summary>
    public string Color { get; private set; } = string.Empty;

    /// <summary>Built-in role: cannot be deleted.</summary>
    public bool IsSystem { get; private set; }

    /// <summary>The administrator role: always every permission.</summary>
    public bool IsAdministrator { get; private set; }

    /// <summary>
    /// Permissions as stored (a <c>text[]</c> column, so a change bumps the role's version and shows in audit_log).
    /// Use <see cref="EffectivePermissions"/> to authorize.
    /// </summary>
    public List<string> StoredPermissions { get; private set; } = [];

    /// <summary>What this role may actually do: all permissions for the administrator, the stored set otherwise.</summary>
    public IReadOnlyList<string> EffectivePermissions => IsAdministrator
        ? Permissions.All
        : [.. Permissions.All.Where(StoredPermissions.Contains)];

    /// <summary><paramref name="id"/> is only given by the seed, to keep it idempotent.</summary>
    public static Role Create(string name, string description, string color, IEnumerable<string> permissions, Guid? id = null) =>
        Build(id is { } fixedId ? new Role(fixedId) : new Role(), name, description, color, permissions);

    /// <summary>Creates a built-in role (seed only). Fixed ids keep seeding idempotent.</summary>
    public static Role CreateSystem(Guid id, string name, string description, string color, IEnumerable<string> permissions, bool isAdministrator = false)
    {
        var role = Build(new Role(id), name, description, color, isAdministrator ? [] : permissions);
        role.IsSystem = true;
        role.IsAdministrator = isAdministrator;
        return role;
    }

    public void Update(string name, string description, string color)
    {
        Name = name.Trim();
        Description = description.Trim();
        Color = color.Trim();
    }

    /// <summary>Replaces the permission set. Unknown keys are rejected; the administrator's set is fixed.</summary>
    public Result SetPermissions(IEnumerable<string> permissions)
    {
        if (IsAdministrator)
        {
            return RoleErrors.AdministratorPermissionsFixed;
        }

        var wanted = permissions.Distinct(StringComparer.Ordinal).ToList();
        var unknown = wanted.Where(p => !Permissions.IsKnown(p)).ToList();
        if (unknown.Count > 0)
        {
            return RoleErrors.UnknownPermissions(unknown);
        }

        // A new list in catalog order, so EF Core always sees the change.
        StoredPermissions = [.. Permissions.All.Where(wanted.Contains)];
        return Result.Success();
    }

    /// <summary>R2. R3 (no employees) needs the database and is checked by the handler.</summary>
    public Result EnsureDeletable() => IsSystem ? RoleErrors.SystemRoleCannotBeDeleted : Result.Success();

    public static bool IsValidColor(string color) => ColorPattern().IsMatch(color);

    private static Role Build(Role role, string name, string description, string color, IEnumerable<string> permissions)
    {
        role.Update(name, description, color);
        var result = role.SetPermissions(permissions);
        if (result.IsFailure)
        {
            throw new ArgumentException(result.Error.Description, nameof(permissions));
        }

        return role;
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorPattern();
}
