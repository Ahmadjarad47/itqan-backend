using Erp101.Domain.People;

namespace Erp101.Domain.UnitTests.People;

public sealed class RoleTests
{
    private static Role Planner() =>
        Role.Create("مهندس تخطيط", "", "#428177", [Permissions.DashboardView, Permissions.BomEdit]);

    [Theory]
    [InlineData(new[] { "admin.users", "dashboard.view" }, new[] { "dashboard.view" }, true)]
    [InlineData(new[] { "admin.users" }, new[] { "admin.users" }, true)]
    [InlineData(new[] { "admin.users" }, new string[0], true)]
    [InlineData(new[] { "admin.users" }, new[] { "admin.users", "admin.roles" }, false)]
    [InlineData(new string[0], new[] { "dashboard.view" }, false)]
    public void R12_permissions_are_covered_only_when_all_are_held(string[] held, string[] wanted, bool covered) =>
        Assert.Equal(covered, Permissions.Covers(held, wanted));

    [Fact]
    public void Catalog_has_the_twenty_one_permissions_of_the_front_end()
    {
        Assert.Equal(21, Permissions.All.Count);
        Assert.Equal(Permissions.All.Count, Permissions.All.Distinct().Count());
        Assert.Contains(Permissions.AdminFields, Permissions.All);
        Assert.Contains(Permissions.AdminAudit, Permissions.All);
    }

    [Fact]
    public void Administrator_always_has_every_permission()
    {
        var admin = Role.CreateSystem(Guid.CreateVersion7(), "مدير النظام", "", "#054239", [], isAdministrator: true);

        Assert.Equal(Permissions.All, admin.EffectivePermissions);
    }

    [Fact]
    public void Administrator_permissions_cannot_be_changed_R1()
    {
        var admin = Role.CreateSystem(Guid.CreateVersion7(), "مدير النظام", "", "#054239", [], isAdministrator: true);

        var result = admin.SetPermissions([Permissions.DashboardView]);

        Assert.Equal(RoleErrors.AdministratorPermissionsFixed, result.Error);
        Assert.Equal(Permissions.All, admin.EffectivePermissions);
    }

    [Fact]
    public void Set_permissions_replaces_the_set_in_catalog_order()
    {
        var role = Planner();

        var result = role.SetPermissions([Permissions.TasksOwn, Permissions.DashboardView, Permissions.TasksOwn]);

        Assert.True(result.IsSuccess);
        Assert.Equal([Permissions.DashboardView, Permissions.TasksOwn], role.EffectivePermissions);
    }

    [Fact]
    public void Unknown_permissions_are_rejected_and_nothing_changes()
    {
        var role = Planner();

        var result = role.SetPermissions([Permissions.DashboardView, "bom.destroy"]);

        Assert.Equal("Role.UnknownPermissions", result.Error.Code);
        Assert.Equal([Permissions.DashboardView, Permissions.BomEdit], role.EffectivePermissions);
    }

    [Fact]
    public void System_roles_cannot_be_deleted_R2()
    {
        var system = Role.CreateSystem(Guid.CreateVersion7(), "موظف إنتاج", "", "#3d3a3b", [Permissions.TasksOwn]);

        Assert.Equal(RoleErrors.SystemRoleCannotBeDeleted, system.EnsureDeletable().Error);
        Assert.True(Planner().EnsureDeletable().IsSuccess);
    }

    [Theory]
    [InlineData("#054239", true)]
    [InlineData("#ABCDEF", true)]
    [InlineData("054239", false)]
    [InlineData("#05423", false)]
    [InlineData("red", false)]
    public void Color_must_be_hex_rrggbb(string color, bool valid)
    {
        Assert.Equal(valid, Role.IsValidColor(color));
    }
}
