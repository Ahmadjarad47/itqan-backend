using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 04 §6. Development only (<c>Seed:Demo</c>): the front end's 11 workstations and about 38 operations on the
/// demo trees, dated relative to today (done, active, late, planned). Idempotent: workstations are added when
/// missing; operations only when there are none at all.
/// </summary>
public static class ProductionSeeder
{
    private const string RejectedNote = "انحراف 1.5 مم عن الأبعاد الاسمية";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Demo"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var stations = DemoProduction.Workstations
            .Select((w, index) => (w.Key, Station: Workstation.Create(w.Code, w.Name, w.Rate, DepartmentId(w.Department), lineId: null, id: WorkstationId(index + 1))))
            .ToDictionary(w => w.Key, w => w.Station);
        // Spec 12: the two lines of the front end's demo. The stations are not placed under them: the company does that as its machines arrive.
        var lines = DemoProduction.Lines.Select((l, index) => Line.Create(l.Code, l.Name, id: LineId(index + 1))).ToList();
        var knownLines = await db.Lines.IgnoreQueryFilters().Select(l => l.Id).ToListAsync(cancellationToken);
        db.Lines.AddRange(lines.Where(l => !knownLines.Contains(l.Id)));
        var existing = await db.Workstations.IgnoreQueryFilters().Select(w => w.Id).ToListAsync(cancellationToken);
        db.Workstations.AddRange(stations.Values.Where(s => !existing.Contains(s.Id)));
        await db.SaveChangesAsync(cancellationToken);

        if (await db.Operations.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var codes = DemoProduction.Routes.Select(r => r.Node)
            .Concat(DemoProduction.Routes.SelectMany(r => r.Operations).SelectMany(o => o.Components ?? []).Select(c => c.Code))
            .Distinct()
            .ToList();
        var nodes = await db.BomNodes.Where(n => codes.Contains(n.Code)).ToDictionaryAsync(n => n.Code, n => n.Id, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var (node, operations) in DemoProduction.Routes)
        {
            if (!nodes.TryGetValue(node, out var nodeId))
            {
                continue;
            }

            for (var i = 0; i < operations.Length; i++)
            {
                db.Operations.Add(Build(operations[i], (i + 1) * RoutingOperation.SequenceStep, nodeId, stations, nodes, today));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static RoutingOperation Build(
        DemoOperation spec, int sequence, Guid nodeId, Dictionary<string, Workstation> stations, Dictionary<string, Guid> nodes, DateOnly today)
    {
        var start = today.AddDays(spec.Start);
        var finish = start.AddDays(spec.Days - 1);
        var location = spec.External is not null ? OperationLocation.External
            : spec.Company is not null ? OperationLocation.Company
            : OperationLocation.Internal;

        var operation = RoutingOperation.Create(nodeId, new OperationPlan(
            sequence,
            spec.Name,
            spec.Description,
            location,
            spec.Ws is null ? null : stations[spec.Ws].Id,
            spec.Company is { } company ? DepartmentId(company.DepartmentKey) : null,
            spec.Company?.Rate ?? 0,
            spec.External?.Name ?? string.Empty,
            spec.External?.UnitCost ?? 0,
            start,
            finish,
            spec.Hours,
            spec.Setup,
            spec.Run,
            string.Empty,
            OperationCostMode.Hourly,
            0,
            spec.Ws is null ? 0 : stations[spec.Ws].RateOn(today), // L4: the operation keeps the price of its station
            0));

        operation.SetInputs((spec.Components ?? [])
            .Where(c => nodes.ContainsKey(c.Code))
            .Select(c => (OperationInputKind.Component, nodes[c.Code], c.Quantity)));

        var done = spec.State == "done";
        var progress = done ? 100 : spec.Progress;
        operation.UpdateProgress(
            ProgressMode.Percent,
            progress,
            0,
            done ? spec.Hours : Math.Round(spec.Hours * progress / 100),
            onTime: spec.State != "late" && spec.Delay is null,
            spec.Delay ?? string.Empty);

        if (done)
        {
            operation.SetCompleted(true, finish, today);
        }

        if (spec.Qc == QcStatus.Passed)
        {
            operation.PassQuality();
        }
        else if (spec.Qc == QcStatus.Rejected)
        {
            operation.RejectQuality(sequence, RejectedNote);
        }

        return operation;
    }

    private static Guid LineId(int index) => new($"01970000-0000-7000-8007-{0xf0000 + index:x12}");

    private static Guid WorkstationId(int index) => new($"01970000-0000-7000-8007-{index:x12}");

    private static Guid DepartmentId(string key) => new($"01970000-0000-7000-8001-00000000000{key}");
}
