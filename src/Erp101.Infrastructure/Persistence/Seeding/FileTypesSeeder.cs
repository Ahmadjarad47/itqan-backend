using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 17 §2. Always: one row per non-picture kind with the built-in list. The FileTypeRules migration inserts the same rows (same ids) in a
/// migrated database; this covers a database built straight from the model. Idempotent: it only adds the kinds that are missing.
/// </summary>
public static class FileTypesSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var present = await db.FileTypeRules.IgnoreQueryFilters().Select(r => r.Kind).ToListAsync(cancellationToken);
        var missing = Enum.GetValues<AttachmentKind>().Where(k => k != AttachmentKind.Image && !present.Contains(k)).ToList();
        foreach (var kind in missing)
        {
            var id = new Guid($"01970000-0000-7000-8017-{(int)kind + 1:x12}");
            db.FileTypeRules.Add(FileTypeRule.Create(kind, AttachmentRules.DefaultExtensions(kind), id).Value);
        }

        if (missing.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
