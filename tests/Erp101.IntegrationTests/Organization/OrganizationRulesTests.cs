using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.Infrastructure.Persistence.Seeding;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Organization;

/// <summary>Spec 01 §8, scenarios 3, 4, 9, 10, 11, 12: permissions and the business rules R1–R8.</summary>
[Collection(ApiCollection.Name)]
public sealed class OrganizationRulesTests(ApiFactory factory)
{
    private static readonly Guid AdminRole = PeopleSeeder.RoleIds.Administrator;
    private static readonly Guid OperatorRole = PeopleSeeder.RoleIds.Operator;
    private static readonly string[] UnknownPermission = ["bom.destroy"];

    [Fact]
    public async Task S3_operator_can_read_but_not_create_departments()
    {
        using var operatorClient = await factory.SignedInClientAsync("e-1@factory.example", ApiFactory.DemoPassword);

        Assert.Equal(HttpStatusCode.OK, (await operatorClient.GetAsync(U("/api/v1/departments"))).StatusCode);

        var create = await operatorClient.PostAsJsonAsync(U("/api/v1/departments"), new { name = "قسم ممنوع", icon = "x" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal("غير مسموح", (await Problem.ReadAsync(create)).Title);
    }

    [Fact]
    public async Task S4_removing_a_permission_applies_on_the_very_next_request()
    {
        using var admin = await factory.AdminClientAsync();
        var (roleId, roleETag) = await CreateRoleAsync(admin, Permissions.DashboardView, Permissions.AdminUsers);
        var (_, email, _) = await CreateEmployeeAsync(admin, roleId);
        using var employee = await factory.SignedInClientAsync(email, "First12345");

        var allowed = await employee.PostAsJsonAsync(U("/api/v1/departments"), new { name = $"قسم {Guid.NewGuid():N}"[..30], icon = "zap" });
        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);

        var removed = await SendAsync(admin, HttpMethod.Put, $"/api/v1/roles/{roleId}/permissions", roleETag, new { permissions = new[] { Permissions.DashboardView } });
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);

        // Same access token, no new sign-in.
        var refused = await employee.PostAsJsonAsync(U("/api/v1/departments"), new { name = $"قسم {Guid.NewGuid():N}"[..30], icon = "zap" });
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
    }

    [Fact]
    public async Task R1_administrator_permissions_are_fixed()
    {
        using var admin = await factory.AdminClientAsync();
        var etag = await ETagOfAsync(admin, $"/api/v1/roles/{AdminRole}");

        var response = await SendAsync(admin, HttpMethod.Put, $"/api/v1/roles/{AdminRole}/permissions", etag, new { permissions = new[] { Permissions.DashboardView } });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Role.AdministratorPermissionsFixed", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task R2_built_in_roles_cannot_be_deleted()
    {
        using var admin = await factory.AdminClientAsync();
        var etag = await ETagOfAsync(admin, $"/api/v1/roles/{OperatorRole}");

        var response = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/roles/{OperatorRole}", etag);

        Assert.Equal("Role.SystemRoleCannotBeDeleted", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task R3_a_role_with_employees_cannot_be_deleted_but_an_empty_one_can()
    {
        using var admin = await factory.AdminClientAsync();
        var (used, usedETag) = await CreateRoleAsync(admin, Permissions.DashboardView);
        await CreateEmployeeAsync(admin, used);
        var (empty, emptyETag) = await CreateRoleAsync(admin, Permissions.DashboardView);

        var refused = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/roles/{used}", usedETag);
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/roles/{empty}", emptyETag);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Role.HasEmployees", await refused.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task R4_the_last_active_administrator_cannot_be_demoted_or_deactivated()
    {
        using var admin = await factory.AdminClientAsync();
        var me = await (await admin.GetAsync(U("/api/v1/me"))).JsonAsync();
        var adminId = me.GetProperty("id").GetGuid();

        // While another administrator is active, this one may be deactivated (by someone else).
        var (otherId, otherEmail, otherETag) = await CreateEmployeeAsync(admin, AdminRole);
        await DeactivateOtherAdministratorsAsync(admin, keep: [adminId, otherId]);
        using var other = await factory.SignedInClientAsync(otherEmail, "First12345");
        var deactivated = await SendAsync(other, HttpMethod.Post, $"/api/v1/employees/{adminId}/deactivate", await ETagOfAsync(other, $"/api/v1/employees/{adminId}"));
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        var reactivated = await SendAsync(other, HttpMethod.Post, $"/api/v1/employees/{adminId}/activate", deactivated.Headers.ETag);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);

        // Remove the other one: the seeded administrator is now the last active one.
        using var adminAgain = await factory.AdminClientAsync();
        // Fresh: signing the other one in cleared their pending password change, which saved them.
        otherETag = await ETagOfAsync(adminAgain, $"/api/v1/employees/{otherId}");
        var removeOther = await SendAsync(adminAgain, HttpMethod.Post, $"/api/v1/employees/{otherId}/deactivate", otherETag);
        Assert.Equal(HttpStatusCode.OK, removeOther.StatusCode);

        var demote = await SendAsync(adminAgain, HttpMethod.Put, $"/api/v1/employees/{adminId}", reactivated.Headers.ETag, new
        {
            name = me.GetProperty("name").GetString(),
            title = me.GetProperty("title").GetString(),
            email = ApiFactory.AdminEmail,
            departmentId = me.GetProperty("department").GetProperty("id").GetGuid(),
            roleId = OperatorRole,
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, demote.StatusCode);
        Assert.Equal("Employee.LastActiveAdministrator", await demote.ProblemCodeAsync());

        // Someone with admin.users but not an administrator cannot touch an administrator at all (R12).
        var (userManagerRole, _) = await CreateRoleAsync(adminAgain, Permissions.AdminUsers);
        var (_, managerEmail, _) = await CreateEmployeeAsync(adminAgain, userManagerRole);
        using var manager = await factory.SignedInClientAsync(managerEmail, "First12345");
        var deactivateLast = await SendAsync(manager, HttpMethod.Post, $"/api/v1/employees/{adminId}/deactivate", reactivated.Headers.ETag);
        await AssertBeyondOwnPermissionsAsync(deactivateLast);
    }

    [Fact]
    public async Task R12_a_user_manager_cannot_reach_above_their_own_permissions()
    {
        using var admin = await factory.AdminClientAsync();
        var (managerRole, _) = await CreateRoleAsync(admin, Permissions.DashboardView, Permissions.AdminUsers);
        var (weakerRole, _) = await CreateRoleAsync(admin, Permissions.DashboardView);
        var (managerId, managerEmail, _) = await CreateEmployeeAsync(admin, managerRole);
        var (strongId, _, _) = await CreateEmployeeAsync(admin, AdminRole);
        using var manager = await factory.SignedInClientAsync(managerEmail, "First12345");
        var departmentId = await AnyDepartmentIdAsync(admin);

        object Profile(Guid roleId) => new
        {
            name = "موظف اختبار",
            title = "فني",
            email = $"t-{Guid.NewGuid():N}@factory.example",
            departmentId,
            roleId,
            password = "First12345",
        };

        // Granting: a new administrator, or making themselves one.
        await AssertBeyondOwnPermissionsAsync(await manager.PostAsJsonAsync(U("/api/v1/employees"), Profile(AdminRole)));
        var ownETag = await ETagOfAsync(manager, $"/api/v1/employees/{managerId}");
        await AssertBeyondOwnPermissionsAsync(await SendAsync(manager, HttpMethod.Put, $"/api/v1/employees/{managerId}", ownETag, Profile(AdminRole)));

        // Acting on someone stronger: take over, rename or switch off an administrator.
        await AssertBeyondOwnPermissionsAsync(
            await manager.PostAsJsonAsync(U($"/api/v1/employees/{strongId}/reset-password"), new { newPassword = "Taken12345" }));
        var strongETag = await ETagOfAsync(manager, $"/api/v1/employees/{strongId}");
        await AssertBeyondOwnPermissionsAsync(await SendAsync(manager, HttpMethod.Put, $"/api/v1/employees/{strongId}", strongETag, Profile(weakerRole)));
        await AssertBeyondOwnPermissionsAsync(await SendAsync(manager, HttpMethod.Post, $"/api/v1/employees/{strongId}/deactivate", strongETag));

        // Within their own permissions everything still works.
        var created = await manager.PostAsJsonAsync(U("/api/v1/employees"), Profile(weakerRole));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Fact]
    public async Task R12_a_role_manager_cannot_add_permissions_they_do_not_hold()
    {
        using var admin = await factory.AdminClientAsync();
        var (managerRole, _) = await CreateRoleAsync(admin, Permissions.DashboardView, Permissions.AdminRoles);
        var (strongRole, strongETag) = await CreateRoleAsync(admin, Permissions.AdminUsers);
        var (_, managerEmail, _) = await CreateEmployeeAsync(admin, managerRole);
        using var manager = await factory.SignedInClientAsync(managerEmail, "First12345");

        var ownETag = await ETagOfAsync(manager, $"/api/v1/roles/{managerRole}");
        await AssertBeyondOwnPermissionsAsync(await SendAsync(manager, HttpMethod.Put, $"/api/v1/roles/{managerRole}/permissions", ownETag,
            new { permissions = new[] { Permissions.DashboardView, Permissions.AdminRoles, Permissions.AdminUsers } }));
        await AssertBeyondOwnPermissionsAsync(await SendAsync(manager, HttpMethod.Put, $"/api/v1/roles/{strongRole}/permissions", strongETag,
            new { permissions = new[] { Permissions.DashboardView } }));
        await AssertBeyondOwnPermissionsAsync(await SendAsync(manager, HttpMethod.Delete, $"/api/v1/roles/{strongRole}", strongETag));
        await AssertBeyondOwnPermissionsAsync(await manager.PostAsJsonAsync(U("/api/v1/roles"),
            new { name = $"نسخة {Guid.NewGuid():N}", description = "", color = "#33658a", copyFromRoleId = AdminRole }));

        var allowed = await SendAsync(manager, HttpMethod.Put, $"/api/v1/roles/{managerRole}/permissions", ownETag,
            new { permissions = new[] { Permissions.DashboardView, Permissions.AdminRoles } });
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    private static async Task AssertBeyondOwnPermissionsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("People.BeyondOwnPermissions", await response.ProblemCodeAsync());
    }

    private static async Task DeactivateOtherAdministratorsAsync(HttpClient admin, Guid[] keep)
    {
        var active = await (await admin.GetAsync(U($"/api/v1/employees?roleId={AdminRole}&active=true&pageSize=200"))).JsonAsync();
        foreach (var id in active.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("id").GetGuid()).Where(id => !keep.Contains(id)))
        {
            var response = await SendAsync(admin, HttpMethod.Post, $"/api/v1/employees/{id}/deactivate", await ETagOfAsync(admin, $"/api/v1/employees/{id}"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task R5_you_cannot_deactivate_yourself()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, email, _) = await CreateEmployeeAsync(admin, AdminRole);
        using var self = await factory.SignedInClientAsync(email, "First12345");
        var id = (await (await self.GetAsync(U("/api/v1/me"))).JsonAsync()).GetProperty("id").GetGuid();
        var etag = await ETagOfAsync(self, $"/api/v1/employees/{id}");

        var response = await SendAsync(self, HttpMethod.Post, $"/api/v1/employees/{id}/deactivate", etag);

        Assert.Equal("Employee.CannotDeactivateSelf", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task R6_email_is_unique_whatever_the_letter_case()
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.PostAsJsonAsync(U("/api/v1/employees"), new
        {
            name = "نسخة",
            title = "فني",
            email = "E-1@Factory.Example",
            departmentId = await AnyDepartmentIdAsync(admin),
            roleId = OperatorRole,
            password = "First12345",
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Employee.EmailTaken", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task R7_department_and_role_names_are_unique()
    {
        using var admin = await factory.AdminClientAsync();

        var department = await admin.PostAsJsonAsync(U("/api/v1/departments"), new { name = "قسم التجميع", icon = "wrench" });
        var role = await admin.PostAsJsonAsync(U("/api/v1/roles"), new { name = "موظف إنتاج", description = "", color = "#000000" });

        Assert.Equal("Department.NameTaken", await department.ProblemCodeAsync());
        Assert.Equal("Role.NameTaken", await role.ProblemCodeAsync());
    }

    [Fact]
    public async Task R8_a_department_with_employees_cannot_be_deleted_but_an_empty_one_can()
    {
        using var admin = await factory.AdminClientAsync();
        var busy = await AnyDepartmentIdAsync(admin);
        var created = await admin.PostAsJsonAsync(U("/api/v1/departments"), new { name = $"قسم مؤقت {Guid.NewGuid():N}"[..30], icon = "zap" });
        var emptyId = (await created.JsonAsync()).GetProperty("id").GetGuid();

        var refused = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/departments/{busy}", await ETagOfAsync(admin, $"/api/v1/departments/{busy}"));
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/departments/{emptyId}", created.Headers.ETag);

        Assert.Equal("Department.HasEmployees", await refused.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task R11_a_new_role_copies_permissions_or_gets_only_the_dashboard()
    {
        using var admin = await factory.AdminClientAsync();

        var copy = await admin.PostAsJsonAsync(U("/api/v1/roles"), new
        {
            name = $"نسخة {Guid.NewGuid():N}"[..30], description = "", color = "#000000", copyFromRoleId = PeopleSeeder.RoleIds.Buyer,
        });
        var plain = await admin.PostAsJsonAsync(U("/api/v1/roles"), new { name = $"فارغ {Guid.NewGuid():N}"[..30], description = "", color = "#000000" });

        Assert.Contains(Permissions.SuppliersManage, Perms(await copy.JsonAsync()));
        Assert.Equal(Permissions.DashboardView, Assert.Single(Perms(await plain.JsonAsync())));

        static string[] Perms(JsonElement role) => [.. role.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()!)];
    }

    [Fact]
    public async Task Unknown_permission_is_400()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, etag) = await CreateRoleAsync(admin, Permissions.DashboardView);

        var response = await SendAsync(admin, HttpMethod.Put, $"/api/v1/roles/{id}/permissions", etag, new { permissions = UnknownPermission });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Role.UnknownPermissions", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task S10_editing_a_department_with_a_stale_etag_is_412()
    {
        using var admin = await factory.AdminClientAsync();
        var created = await admin.PostAsJsonAsync(U("/api/v1/departments"), new { name = $"قسم {Guid.NewGuid():N}"[..30], icon = "zap" });
        var id = (await created.JsonAsync()).GetProperty("id").GetGuid();
        var stale = created.Headers.ETag;

        var first = await SendAsync(admin, HttpMethod.Put, $"/api/v1/departments/{id}", stale, new { name = $"أ {Guid.NewGuid():N}"[..30], icon = "zap" });
        var second = await SendAsync(admin, HttpMethod.Put, $"/api/v1/departments/{id}", stale, new { name = $"ب {Guid.NewGuid():N}"[..30], icon = "zap" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, second.StatusCode);
    }

    [Fact]
    public async Task S11_changes_are_audited_with_the_real_user_and_never_the_password()
    {
        using var admin = await factory.AdminClientAsync();
        var adminId = (await (await admin.GetAsync(U("/api/v1/me"))).JsonAsync()).GetProperty("id").GetGuid();
        var (employeeId, _, _) = await CreateEmployeeAsync(admin, OperatorRole, "Secret12345");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var insert = await db.Set<AuditLogEntry>().SingleAsync(e => e.EntityId == employeeId && e.Action == AuditAction.Insert);

        Assert.Equal("people.employees", insert.Entity);
        Assert.Equal(adminId, insert.UserId);
        Assert.Contains("موظف اختبار", insert.After, StringComparison.Ordinal);
        Assert.DoesNotContain("passwordHash", insert.After, StringComparison.Ordinal);
        Assert.DoesNotContain("securityStamp", insert.After, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Employees_list_filters_and_pages()
    {
        using var admin = await factory.AdminClientAsync();

        var welders = await (await admin.GetAsync(U("/api/v1/employees?q=لحّام&pageSize=1"))).JsonAsync();
        var byEmail = await (await admin.GetAsync(U("/api/v1/employees?q=U-BUYER"))).JsonAsync();

        Assert.Equal(2, welders.GetProperty("total").GetInt32());
        Assert.Single(welders.GetProperty("items").EnumerateArray().ToList());
        Assert.True(welders.GetProperty("hasNextPage").GetBoolean());
        Assert.Equal("ليث المصري", byEmail.GetProperty("items")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task S12_every_endpoint_is_documented_under_its_group()
    {
        using var anonymous = factory.CreateClient();
        var document = await (await anonymous.GetAsync(U("/openapi/v1.json"))).JsonAsync();
        var paths = document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();

        string[] expected =
        [
            "/api/v1/auth/login", "/api/v1/auth/refresh", "/api/v1/auth/logout", "/api/v1/me", "/api/v1/me/password",
            "/api/v1/permissions", "/api/v1/departments", "/api/v1/departments/{id}", "/api/v1/roles", "/api/v1/roles/{id}",
            "/api/v1/roles/{id}/permissions", "/api/v1/employees", "/api/v1/employees/{id}", "/api/v1/employees/{id}/activate",
            "/api/v1/employees/{id}/deactivate", "/api/v1/employees/{id}/reset-password",
        ];
        Assert.All(expected, path => Assert.Contains(path, paths));

        var tags = document.GetRawText();
        Assert.Contains("الدخول", tags, StringComparison.Ordinal);
        Assert.Contains("الهيكل التنظيمي", tags, StringComparison.Ordinal);
    }
}
