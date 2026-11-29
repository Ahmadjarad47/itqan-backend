using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec §7. Always: the six built-in roles and one administrator (from <c>Seed:AdminEmail</c> /
/// <c>Seed:AdminPassword</c>). Development only (<c>Seed:Demo</c>): the front end's 11 departments and
/// 13 other employees, all with <c>Seed:DemoPassword</c>. Idempotent: it only adds what is missing.
/// A soft-deleted row is not missing: it keeps its id, and the seeder leaves it deleted (the same in every seeder).
/// </summary>
public static class PeopleSeeder
{
    /// <summary>Fixed ids of the built-in roles (front end ids in comments).</summary>
    public static class RoleIds
    {
        public static readonly Guid Administrator = new("01970000-0000-7000-8000-000000000001");      // r-admin
        public static readonly Guid ProductionManager = new("01970000-0000-7000-8000-000000000002");  // r-production-manager
        public static readonly Guid Planner = new("01970000-0000-7000-8000-000000000003");            // r-planner
        public static readonly Guid Buyer = new("01970000-0000-7000-8000-000000000004");              // r-buyer
        public static readonly Guid Storekeeper = new("01970000-0000-7000-8000-000000000005");        // r-storekeeper
        public static readonly Guid Operator = new("01970000-0000-7000-8000-000000000006");           // r-operator
    }

    private static readonly Guid ManagementDepartmentId = new("01970000-0000-7000-8001-000000000008");

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Employee>>();
        var demo = configuration.GetValue<bool>("Seed:Demo");

        await SeedRolesAsync(db, cancellationToken);
        await SeedDepartmentsAsync(db, demo, cancellationToken);
        await SeedAdministratorAsync(db, users, configuration, demo, cancellationToken);

        if (!demo)
        {
            await RequireNewPasswordsAsync(db, users, cancellationToken);
        }

        if (demo)
        {
            await SeedDemoEmployeesAsync(db, users, Required(configuration, "Seed:DemoPassword"), cancellationToken);
        }
    }

    private static async Task SeedRolesAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        string[] viewAll =
        [
            Permissions.DashboardView, Permissions.ProjectsView, Permissions.CostingView,
            Permissions.ProcurementView, Permissions.InventoryView, Permissions.ProductionView,
        ];

        Role[] roles =
        [
            Role.CreateSystem(RoleIds.Administrator, "مدير النظام", "صلاحيات كاملة على جميع الوحدات وإدارة النظام", "#054239", [], isAdministrator: true),
            Role.CreateSystem(RoleIds.ProductionManager, "مدير الإنتاج", "التخطيط، قرارات التوريد، المسارات وإدارة المهام", "#428177",
                [.. viewAll, Permissions.ProjectsManage, Permissions.BomEdit, Permissions.BomDecide, Permissions.CostingSimulate, Permissions.RoutingEdit, Permissions.TasksManage, Permissions.TasksOwn]),
            Role.CreateSystem(RoleIds.Operator, "موظف إنتاج", "تنفيذ المهام المسندة ومتابعة الإنتاج", "#3d3a3b",
                [Permissions.TasksOwn, Permissions.ProductionView]),
            NonSystem(RoleIds.Planner, "مهندس تخطيط", "تحرير شجرة المنتج ومسارات الإنتاج", "#988561",
                [.. viewAll, Permissions.BomEdit, Permissions.RoutingEdit, Permissions.TasksOwn]),
            NonSystem(RoleIds.Buyer, "مسؤول المشتريات", "طلبات الشراء والموردون", "#33658a",
                [Permissions.DashboardView, Permissions.ProjectsView, Permissions.ProcurementView, Permissions.ProcurementManage, Permissions.SuppliersManage, Permissions.InventoryView, Permissions.CostingView]),
            NonSystem(RoleIds.Storekeeper, "أمين المستودع", "المستودعات وحركات المخزون", "#a8741a",
                [Permissions.DashboardView, Permissions.InventoryView, Permissions.InventoryManage, Permissions.WarehousesManage, Permissions.ProcurementView]),
        ];

        var existing = await db.Roles.IgnoreQueryFilters().Select(r => r.Id).ToListAsync(cancellationToken);
        db.Roles.AddRange(roles.Where(r => !existing.Contains(r.Id)));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The front end marks only admin, production manager and operator as built-in.</summary>
    private static Role NonSystem(Guid id, string name, string description, string color, string[] permissions) =>
        Role.Create(name, description, color, permissions, id);

    private static async Task SeedDepartmentsAsync(ApplicationDbContext db, bool demo, CancellationToken cancellationToken)
    {
        (string Key, string Name, string Icon)[] all =
        [
            ("1", "قسم القص بالليزر", "zap"),
            ("2", "قسم الثني والتشكيل", "layers"),
            ("3", "قسم اللحام والتشطيب", "flame"),
            ("4", "قسم التشغيل CNC", "cog"),
            ("5", "قسم التجميع", "wrench"),
            ("6", "قسم الكهرباء والأتمتة", "cpu"),
            ("7", "قسم مراقبة الجودة", "shield"),
            ("8", "الإدارة العامة", "building"),
            ("9", "قسم التخطيط والهندسة", "tree"),
            ("a", "قسم المشتريات", "cart"),
            ("b", "قسم المستودعات", "warehouse"),
        ];

        // Outside demo only the management department, so the administrator has a home.
        var wanted = demo ? all : all.Where(d => d.Key == "8");
        var existing = await db.Departments.IgnoreQueryFilters().Select(d => d.Id).ToListAsync(cancellationToken);

        db.Departments.AddRange(wanted
            .Select(d => Department.Create(d.Name, d.Icon, DepartmentId(d.Key)))
            .Where(d => !existing.Contains(d.Id)));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedAdministratorAsync(
        ApplicationDbContext db, UserManager<Employee> users, IConfiguration configuration, bool demo, CancellationToken cancellationToken)
    {
        if (await db.Employees.AnyAsync(e => e.RoleId == RoleIds.Administrator, cancellationToken))
        {
            return;
        }

        var email = Required(configuration, "Seed:AdminEmail");
        var password = Required(configuration, "Seed:AdminPassword");

        var admin = Employee.Create("م. نادر العبدالله", "مدير النظام", email, users.NormalizeEmail(email), ManagementDepartmentId, RoleIds.Administrator);
        await CreateAsync(users, admin, password);

        // Outside demo the first password came from a configuration file: it must be changed.
        if (!demo)
        {
            admin.PasswordSetByAdministrator();
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>Passwords that are public because this repository and earlier installers printed them.</summary>
    private static readonly string[] PublishedPasswords = ["Admin12345", "Demo12345"];

    private static async Task RequireNewPasswordsAsync(ApplicationDbContext db, UserManager<Employee> users, CancellationToken cancellationToken)
    {
        var candidates = await db.Employees.Where(e => e.IsActive && !e.MustChangePassword).ToListAsync(cancellationToken);
        foreach (var employee in candidates.Where(e => e.PasswordHash is not null))
        {
            if (PublishedPasswords.Any(known =>
                    users.PasswordHasher.VerifyHashedPassword(employee, employee.PasswordHash!, known) != PasswordVerificationResult.Failed))
            {
                employee.PasswordSetByAdministrator();
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedDemoEmployeesAsync(ApplicationDbContext db, UserManager<Employee> users, string password, CancellationToken cancellationToken)
    {
        (string Key, string Login, string Name, string Title, string Department, Guid Role)[] demo =
        [
            ("02", "u-pm", "م. سامر الحلبي", "مدير الإنتاج والتخطيط", "8", RoleIds.ProductionManager),
            ("03", "u-eng", "م. ريم الصباغ", "مهندسة تخطيط", "9", RoleIds.Planner),
            ("04", "u-buyer", "ليث المصري", "مسؤول المشتريات", "a", RoleIds.Buyer),
            ("05", "u-store", "جمال قدور", "أمين المستودع", "b", RoleIds.Storekeeper),
            ("06", "e-1", "أحمد الخطيب", "فني قص ليزر", "1", RoleIds.Operator),
            ("07", "e-2", "محمد العلي", "فني ثني وتشكيل", "2", RoleIds.Operator),
            ("08", "e-3", "خالد الشامي", "لحّام MIG", "3", RoleIds.Operator),
            ("09", "e-4", "يوسف دياب", "لحّام TIG", "3", RoleIds.Operator),
            ("10", "e-5", "رامي حداد", "مشغل CNC", "4", RoleIds.Operator),
            ("11", "e-6", "عمر السيد", "فني تجميع", "5", RoleIds.Operator),
            ("12", "e-7", "لؤي منصور", "فني كهرباء", "6", RoleIds.Operator),
            ("13", "e-8", "رنا الأحمد", "مهندسة جودة", "7", RoleIds.Operator),
            ("14", "e-9", "هبة النجار", "مهندسة أتمتة", "6", RoleIds.Operator),
        ];

        var existing = await db.Employees.Select(e => e.Id).ToListAsync(cancellationToken);
        foreach (var e in demo)
        {
            var id = new Guid($"01970000-0000-7000-8002-0000000000{e.Key}");
            if (existing.Contains(id))
            {
                continue;
            }

            var email = $"{e.Login}@factory.example";
            await CreateAsync(users, Employee.Create(e.Name, e.Title, email, users.NormalizeEmail(email), DepartmentId(e.Department), e.Role, id), password);
        }
    }

    private static async Task CreateAsync(UserManager<Employee> users, Employee employee, string password)
    {
        var result = await users.CreateAsync(employee, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Seeding employee {employee.Email} failed: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }
    }

    private static Guid DepartmentId(string key) => new($"01970000-0000-7000-8001-00000000000{key}");

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Configuration '{key}' is required to seed the database.");
}
