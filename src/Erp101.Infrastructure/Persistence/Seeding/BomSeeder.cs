using Erp101.Domain.Bom;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 03 §6. Development only (<c>Seed:Demo</c>): the front end's product trees of the 3 demo projects
/// (<c>projects.seed.ts</c>), about 60 components. Codes follow the front end: root = project code, its children
/// <c>&lt;prefix&gt;-&lt;n&gt;</c>, deeper <c>&lt;parent&gt;.&lt;n&gt;</c>. Materials and images come with parts 05 and 09.
/// Idempotent: a demo project whose tree is still only its root gets the full tree.
/// </summary>
public static class BomSeeder
{
    private static readonly Dictionary<Discipline, string> OwnerByDiscipline = new()
    {
        [Discipline.Mechanical] = "u-eng",
        [Discipline.Electrical] = "e-7",
        [Discipline.Electronic] = "e-9",
        [Discipline.Pneumatic] = "e-6",
        [Discipline.Hydraulic] = "e-5",
        [Discipline.Software] = "e-9",
        [Discipline.Other] = "u-eng",
    };

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Demo"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var owners = await db.Employees
            .Where(e => e.Email != null && e.Email.EndsWith("@factory.example"))
            .ToDictionaryAsync(e => e.Email![..e.Email!.IndexOf('@')], e => e.Id, cancellationToken);

        foreach (var (projectId, prefix, root) in DemoTrees.All)
        {
            var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == projectId, cancellationToken);
            var existing = await db.BomNodes.Where(n => n.ProjectId == projectId).ToListAsync(cancellationToken);
            var ever = await db.BomNodes.IgnoreQueryFilters().CountAsync(n => n.ProjectId == projectId, cancellationToken);
            if (project is null || ever > 1)
            {
                continue;
            }

            // A root made by the migration backfill (or by an older seed) is replaced by the demo one.
            db.BomNodes.RemoveRange(existing);
            var rootNode = BomNode.CreateRoot(projectId, project.Code, root.Name, root.Description, root.Discipline ?? Discipline.Mechanical);
            rootNode.Update(rootNode.Code, rootNode.Name, rootNode.Description, rootNode.Discipline, Owner(owners, "u-pm"), 1, UnitOfMeasure.Pcs);
            db.BomNodes.Add(rootNode);
            AddChildren(db, owners, rootNode, root, prefix, isRoot: true);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static void AddChildren(ApplicationDbContext db, Dictionary<string, Guid> owners, BomNode parent, DemoNode spec, string prefix, bool isRoot)
    {
        var index = 0;
        foreach (var child in spec.Children)
        {
            index++;
            var code = isRoot ? $"{prefix}-{index}" : $"{parent.Code}.{index}";
            var discipline = child.Discipline ?? parent.Discipline;
            var node = BomNode.CreateChild(
                parent, code, child.Name, child.Description, discipline, Owner(owners, OwnerByDiscipline[discipline]), child.Quantity, child.Unit);
            if (child.Decision is not null || child.Price is not null)
            {
                node.Decide(child.Decision, child.Price);
                node.ClearDomainEvents();
            }

            db.BomNodes.Add(node);
            AddChildren(db, owners, node, child, prefix, isRoot: false);
        }
    }

    private static Guid? Owner(Dictionary<string, Guid> owners, string login) => owners.TryGetValue(login, out var id) ? id : null;
}
