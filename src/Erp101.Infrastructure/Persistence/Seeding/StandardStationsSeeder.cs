using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 21 §6. Always (every installation): the owner's standard stations (<see cref="StandardStations"/>), price 0 and under no line, each
/// with its operations. Idempotent and respectful of the user: rows are recognised by fixed id (deleted ones too, through
/// <c>IgnoreQueryFilters</c>), so what the user deleted never comes back; a station whose code another station already uses is skipped; with
/// no department yet nothing is added (the next start tries again).
/// </summary>
public static class StandardStationsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var departments = await db.Departments.AsNoTracking().OrderBy(d => d.CreatedAt).Select(d => new { d.Id, d.Name }).ToListAsync(cancellationToken);
        if (departments.Count == 0)
        {
            return;
        }

        var knownStations = await db.Workstations.IgnoreQueryFilters().Select(w => new { w.Id, w.Code }).ToListAsync(cancellationToken);
        var knownOperations = (await db.StationOperations.IgnoreQueryFilters().Select(o => o.Id).ToListAsync(cancellationToken)).ToHashSet();
        var changed = false;

        for (var s = 0; s < StandardStations.All.Length; s++)
        {
            var spec = StandardStations.All[s];
            var stationId = StandardStations.StationId(s + 1);
            if (!knownStations.Exists(w => w.Id == stationId))
            {
                if (knownStations.Exists(w => w.Code == spec.Code))
                {
                    continue; // the company already has a station with this code: leave it alone
                }

                var department = departments.Find(d => spec.DepartmentKeywords.Any(k => d.Name.Contains(k, StringComparison.OrdinalIgnoreCase))) ?? departments[0];
                db.Workstations.Add(Workstation.Create(spec.Code, spec.Name, 0, department.Id, lineId: null, id: stationId));
                changed = true;
            }

            for (var o = 0; o < spec.Operations.Length; o++)
            {
                var operationId = StandardStations.OperationId(s + 1, o + 1);
                if (knownOperations.Contains(operationId))
                {
                    continue;
                }

                db.StationOperations.Add(StationOperation.Create(
                    stationId, o + 1, spec.Operations[o], StationOperation.DefaultSetupMinutes, StationOperation.DefaultRunMinutesPerUnit, operationId));
                changed = true;
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
