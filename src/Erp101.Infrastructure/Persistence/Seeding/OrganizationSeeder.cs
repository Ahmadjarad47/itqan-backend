using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 02 §6. Always: the company row (<c>Seed:CompanyCode</c> / <c>Seed:CompanyName</c>, default RAD / الشركة).
/// Development only (<c>Seed:Demo</c>): the front end's 2 programs, 3 projects and 6 models with their units.
/// Idempotent: it only adds what is missing.
/// </summary>
public static class OrganizationSeeder
{
    private static readonly Guid ProgramA = new("01970000-0000-7000-8004-000000000001");
    private static readonly Guid ProgramB = new("01970000-0000-7000-8004-000000000002");

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (!await db.CompanyProfiles.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            db.CompanyProfiles.Add(CompanyProfile.Create(
                configuration["Seed:CompanyCode"] is { Length: > 0 } code ? code : "RAD",
                configuration["Seed:CompanyName"] is { Length: > 0 } name ? name : "الشركة"));
            await db.SaveChangesAsync(cancellationToken);
        }

        if (configuration.GetValue<bool>("Seed:Demo"))
        {
            await SeedDemoAsync(db, cancellationToken);
        }
    }

    private static async Task SeedDemoAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Programs.IgnoreQueryFilters().AnyAsync(cancellationToken) || await db.Projects.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        db.Programs.AddRange(
            Program.Create("A", "برنامج خطوط الإنتاج والنقل", "خطوط التعبئة وأنظمة النقل للمصانع", ProgramA),
            Program.Create("B", "برنامج المكابس والتشكيل", "مكابس هيدروليكية ومعدات التشكيل", ProgramB));

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var atl = Demo(db, "1", "ATL-200", "خط تعبئة آلي للسوائل ATL-200", "معمل الشرق للصناعات الغذائية", ProgramA, 3, today.AddDays(75), ProjectStatus.Active);
        var hp = Demo(db, "2", "HP-50", "مكبس هيدروليكي 50 طن HP-50", "مجموعة الفرات للصناعات المعدنية", ProgramB, 5, today.AddDays(100), ProjectStatus.Active);
        var cv = Demo(db, "3", "CV-12", "ناقل سيور معياري CV-12", "شركة العاصي للإسمنت ومواد البناء", ProgramA, 10, today.AddDays(140), ProjectStatus.Planning);

        // Spec 13, C15: serials run across a project's models, as <project code>_<n>.
        var atlUnits = Model(db, "1", atl, "ATL-200", 0, "ATL-200.1", "ست فوهات — سوائل خفيفة", "", SerialUnitStatus.Testing, SerialUnitStatus.InProduction);
        Model(db, "2", atl, "ATL-200", atlUnits, "ATL-200.2", "ثماني فوهات مع غطاء آلي", "نسخة موسعة مع وحدة إغلاق أغطية", SerialUnitStatus.Planned);
        var hpUnits = Model(db, "3", hp, "HP-50", 0, "HP-50.1", "مع ستارة أمان ضوئية", "", SerialUnitStatus.Delivered, SerialUnitStatus.InProduction, SerialUnitStatus.InProduction);
        Model(db, "4", hp, "HP-50", hpUnits, "HP-50.2", "مع ستارة أمان ووسادة سفلية", "", SerialUnitStatus.Planned, SerialUnitStatus.Planned);
        Model(db, "5", cv, "CV-12", 0, "CV-12.1", "سرعة ثابتة", "");
        Model(db, "6", cv, "CV-12", 0, "CV-12.2", "سرعة متغيرة VFD", "");

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Guid Demo(
        ApplicationDbContext db, string key, string code, string name, string customer, Guid programId, int quantity, DateOnly due, ProjectStatus status)
    {
        var project = Project.Create(code, name, customer, programId, quantity, due, new Guid($"01970000-0000-7000-8005-00000000000{key}"));
        project.Update(name, customer, programId, quantity, due, status);
        db.Projects.Add(project);
        return project.Id;
    }

    /// <summary>Returns the highest unit number of the project after this model.</summary>
    private static int Model(
        ApplicationDbContext db, string key, Guid projectId, string projectCode, int highest, string code, string name, string description, params SerialUnitStatus[] units)
    {
        var model = ProjectModel.Create(projectId, code, name, description, new Guid($"01970000-0000-7000-8006-00000000000{key}"));
        if (units.Length > 0)
        {
            var added = model.AddUnits(units.Length, projectCode, highest).Value;
            highest += units.Length;
            for (var i = 0; i < units.Length; i++)
            {
                model.UpdateUnit(added[i].Id, units[i], string.Empty);
            }
        }

        db.ProjectModels.Add(model);
        return highest;
    }
}
