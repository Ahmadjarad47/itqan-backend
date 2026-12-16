using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Seeding;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Production.ProductionApi;

namespace Erp101.IntegrationTests.Production;

/// <summary>The rules of docs/modules/21-line-route-builder.md §4 and the standard stations of §6.</summary>
[Collection(ApiCollection.Name)]
public sealed class LineRouteBuilderTests(ApiFactory factory)
{
    private static string Code(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..14];

    /// <summary>Names of lines and stations are unique, and the test database is shared, so every test brings its own.</summary>
    private static string Unique(string name) => $"{name} {Guid.NewGuid():N}"[..(name.Length + 9)];

    private static async Task<Guid> LineAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { code = Code("LN"), name = Unique("خط") });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    private static async Task<HttpResponseMessage> AddStationOperationAsync(HttpClient client, Guid workstationId, string name, decimal? setup = null, decimal? run = null) =>
        await client.PostAsJsonAsync(U("/api/v1/station-operations"), new { workstationId, name, setupMinutes = setup, runMinutesPerUnit = run });

    /// <summary>A station with its operations (default minutes); returns their ids in order.</summary>
    private static async Task<(Guid Id, List<Guid> Operations)> StationAsync(
        HttpClient admin, string code, string name, decimal rate, Guid? lineId, params string[] operations)
    {
        var response = await admin.PostAsJsonAsync(U("/api/v1/workstations"), new
        {
            code, name = lineId is null ? Unique(name) : name, hourlyRate = rate, departmentId = await AnyDepartmentIdAsync(admin), lineId,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.JsonAsync()).GetProperty("id").GetGuid();
        var ids = new List<Guid>();
        foreach (var operation in operations)
        {
            var added = await AddStationOperationAsync(admin, id, operation);
            Assert.Equal(HttpStatusCode.Created, added.StatusCode);
            ids.Add((await added.JsonAsync()).GetProperty("id").GetGuid());
        }

        return (id, ids);
    }

    private static async Task<List<JsonElement>> StationOperationsAsync(HttpClient client, Guid workstationId)
    {
        var response = await client.GetAsync(U($"/api/v1/station-operations?workstationId={workstationId}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await response.JsonAsync()).EnumerateArray()];
    }

    private static List<string?> Names(IEnumerable<JsonElement> rows) => [.. rows.Select(r => r.GetProperty("name").GetString())];

    private static async Task<HttpResponseMessage> FromLineAsync(HttpClient client, Guid nodeId, Guid lineId, params object[] stations) =>
        await client.PostAsJsonAsync(U($"/api/v1/nodes/{nodeId}/operations/from-line"), new { lineId, stations });

    [Fact]
    public async Task S1_station_operations_are_added_edited_moved_and_deleted_row_by_row()
    {
        using var admin = await factory.AdminClientAsync();
        var (station, _) = await StationAsync(admin, Code("WS"), "مخرطة", 40, null);
        var (other, _) = await StationAsync(admin, Code("WS"), "فريزة", 50, null, "تفريز");

        var created = await AddStationOperationAsync(admin, station, " خشنة ", 20, 12);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var rough = await created.JsonAsync();
        Assert.Equal("خشنة", rough.GetProperty("name").GetString());
        Assert.Equal(1, rough.GetProperty("order").GetInt32());
        Assert.Equal(20m, rough.GetProperty("setupMinutes").GetDecimal());
        Assert.False(string.IsNullOrEmpty(rough.GetProperty("workstationCode").GetString()));
        var fine = await (await AddStationOperationAsync(admin, station, "ناعمة")).JsonAsync();
        Assert.Equal(2, fine.GetProperty("order").GetInt32());
        Assert.Equal(15m, fine.GetProperty("setupMinutes").GetDecimal()); // defaults
        Assert.Equal(30m, fine.GetProperty("runMinutesPerUnit").GetDecimal());
        var roughId = rough.GetProperty("id").GetGuid();
        var fineId = fine.GetProperty("id").GetGuid();

        // Only this station's rows, in order; the stations list counts them.
        Assert.Equal(["خشنة", "ناعمة"], Names(await StationOperationsAsync(admin, station)));
        var listed = (await (await admin.GetAsync(U("/api/v1/workstations"))).JsonAsync()).EnumerateArray().Single(w => w.GetProperty("id").GetGuid() == station);
        Assert.Equal(2, listed.GetProperty("stationOperationCount").GetInt32());

        // Edit with If-Match: a stale ETag is refused, a missing one asked for.
        var etag = await ETagOfAsync(admin, $"/api/v1/station-operations/{fineId}");
        var edit = new { workstationId = station, name = "ناعمة جداً", setupMinutes = 5, runMinutesPerUnit = 4 };
        var saved = await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{fineId}", etag, edit);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(5m, (await saved.JsonAsync()).GetProperty("setupMinutes").GetDecimal());
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{fineId}", etag, edit)).StatusCode);
        Assert.Equal((HttpStatusCode)428, (await admin.PutAsJsonAsync(U($"/api/v1/station-operations/{fineId}"), edit)).StatusCode);

        // Move up swaps with the neighbour; at the top nothing changes.
        var moved = await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{fineId}/move", saved.Headers.ETag!, new { step = -1 });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(["ناعمة جداً", "خشنة"], Names(await StationOperationsAsync(admin, station)));
        var top = await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{fineId}/move", moved.Headers.ETag!, new { step = -1 });
        Assert.Equal(HttpStatusCode.OK, top.StatusCode);
        Assert.Equal(["ناعمة جداً", "خشنة"], Names(await StationOperationsAsync(admin, station)));

        // Another station: it goes to the end of that station's list.
        var roughEtag = await ETagOfAsync(admin, $"/api/v1/station-operations/{roughId}");
        var transferred = await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{roughId}", roughEtag, new { workstationId = other, name = "خشنة" });
        Assert.Equal(HttpStatusCode.OK, transferred.StatusCode);
        Assert.Equal(["تفريز", "خشنة"], Names(await StationOperationsAsync(admin, other)));
        Assert.Equal(20m, (await transferred.JsonAsync()).GetProperty("setupMinutes").GetDecimal()); // minutes not sent stay

        // Delete with If-Match; then it is gone.
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/station-operations/{roughId}", transferred.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/station-operations/{roughId}"))).StatusCode);

        // Refusals.
        Assert.Equal(HttpStatusCode.BadRequest, (await AddStationOperationAsync(admin, station, "", -1)).StatusCode);
        Assert.Equal("StationOperation.WorkstationNotFound", await (await AddStationOperationAsync(admin, Guid.NewGuid(), "x")).ProblemCodeAsync());
    }

    [Fact]
    public async Task A_station_may_have_no_department()
    {
        using var admin = await factory.AdminClientAsync();
        var code = Code("WS");
        var created = await admin.PostAsJsonAsync(U("/api/v1/workstations"), new { code, name = Unique("بلا قسم"), hourlyRate = 5 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.JsonAsync();
        Assert.Equal(JsonValueKind.Null, body.GetProperty("departmentId").ValueKind);
        var id = body.GetProperty("id").GetGuid();

        // Listed with no department name; an edit can keep it empty or set one.
        var listed = (await (await admin.GetAsync(U("/api/v1/workstations"))).JsonAsync()).EnumerateArray().Single(w => w.GetProperty("id").GetGuid() == id);
        Assert.Equal(JsonValueKind.Null, listed.GetProperty("departmentName").ValueKind);
        var department = await AnyDepartmentIdAsync(admin);
        var edited = await SendAsync(admin, HttpMethod.Put, $"/api/v1/workstations/{id}", created.Headers.ETag!, new { code, name = Unique("بقسم"), departmentId = department });
        Assert.Equal(department, (await edited.JsonAsync()).GetProperty("departmentId").GetGuid());
        Assert.Equal(
            "Workstation.DepartmentNotFound",
            await (await admin.PostAsJsonAsync(U("/api/v1/workstations"), new { code = Code("WS"), name = Unique("x"), hourlyRate = 1, departmentId = Guid.NewGuid() })).ProblemCodeAsync());
    }

    [Fact]
    public async Task S13_a_station_with_operations_of_its_own_is_not_deleted()
    {
        using var admin = await factory.AdminClientAsync();
        var (station, operations) = await StationAsync(admin, Code("WS"), "مخرطة", 40, null, "خراطة", "تفريز");
        var path = $"/api/v1/workstations/{station}";

        var refused = await SendAsync(admin, HttpMethod.Delete, path, await ETagOfAsync(admin, path));
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Workstation.HasStationOperations", await refused.ProblemCodeAsync());
        Assert.Equal(["خراطة", "تفريز"], Names(await StationOperationsAsync(admin, station)));

        // With its operations deleted, the station goes.
        foreach (var operation in operations)
        {
            var opPath = $"/api/v1/station-operations/{operation}";
            Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, opPath, await ETagOfAsync(admin, opPath))).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, path, await ETagOfAsync(admin, path))).StatusCode);
    }

    [Fact]
    public async Task S12_operations_are_copied_from_another_station_and_the_originals_stay()
    {
        using var admin = await factory.AdminClientAsync();
        var (source, sourceOps) = await StationAsync(admin, Code("WS"), "مصدر", 10, null, "قص", "ثني", "لحام");
        var (target, _) = await StationAsync(admin, Code("WS"), "هدف", 10, null, "موجودة");
        var etag = await ETagOfAsync(admin, $"/api/v1/station-operations/{sourceOps[2]}");
        await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{sourceOps[2]}", etag, new { workstationId = source, name = "لحام", setupMinutes = 7, runMinutesPerUnit = 3 });

        // Ticked in any order: copied in the source's order, after what the station already has.
        var copied = await admin.PostAsJsonAsync(U("/api/v1/station-operations/copy"), new { workstationId = target, operationIds = new[] { sourceOps[2], sourceOps[0] } });
        Assert.Equal(HttpStatusCode.Created, copied.StatusCode);
        var copies = (await copied.JsonAsync()).EnumerateArray().ToList();
        Assert.Equal(["قص", "لحام"], Names(copies));
        Assert.All(copies, c => Assert.Equal(target, c.GetProperty("workstationId").GetGuid()));
        Assert.Equal(7m, copies[1].GetProperty("setupMinutes").GetDecimal());

        Assert.Equal(["موجودة", "قص", "لحام"], Names(await StationOperationsAsync(admin, target)));
        Assert.Equal(["قص", "ثني", "لحام"], Names(await StationOperationsAsync(admin, source))); // the originals stay

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(U("/api/v1/station-operations/copy"), new { workstationId = target, operationIds = Array.Empty<Guid>() })).StatusCode);
        Assert.Equal(
            "StationOperation.NotFound",
            await (await admin.PostAsJsonAsync(U("/api/v1/station-operations/copy"), new { workstationId = target, operationIds = new[] { Guid.NewGuid() } })).ProblemCodeAsync());
        Assert.Equal(
            "StationOperation.WorkstationNotFound",
            await (await admin.PostAsJsonAsync(U("/api/v1/station-operations/copy"), new { workstationId = Guid.NewGuid(), operationIds = new[] { sourceOps[0] } })).ProblemCodeAsync());
    }

    [Fact]
    public async Task S2_S3_S4_the_picked_stations_add_their_ticked_operations_in_order_at_the_end_of_the_route()
    {
        using var admin = await factory.AdminClientAsync();
        var line = await LineAsync(admin);
        var prefix = Code("R");
        var (lathe, latheOps) = await StationAsync(admin, prefix + "-A", "مخرطة", 40, line, "خشنة", "ناعمة", "قص");
        var (mill, _) = await StationAsync(admin, prefix + "-B", "فريزة", 55, line, "تفريز");
        var (drill, _) = await StationAsync(admin, prefix + "-C", "مثقب", 30, line);
        var roughEtag = await ETagOfAsync(admin, $"/api/v1/station-operations/{latheOps[0]}");
        Assert.Equal(
            HttpStatusCode.OK,
            (await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{latheOps[0]}", roughEtag, new { workstationId = lathe, name = "خشنة", setupMinutes = 20, runMinutesPerUnit = 12 })).StatusCode);

        // S2: by code, with operations in order.
        var stations = await (await admin.GetAsync(U($"/api/v1/production/lines/{line}/stations"))).JsonAsync();
        Assert.Equal([lathe, mill, drill], stations.EnumerateArray().Select(s => s.GetProperty("id").GetGuid()));
        Assert.Equal(latheOps, stations[0].GetProperty("operations").EnumerateArray().Select(o => o.GetProperty("id").GetGuid()));
        Assert.Equal(40m, stations[0].GetProperty("hourlyRate").GetDecimal());

        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var (_, _, existing) = await AddOpAsync(admin, nodeId);

        // The planner puts the drill first, keeps two of the lathe's operations (in the station's order, whatever order sent), drops the mill.
        var response = await FromLineAsync(admin, nodeId, line,
            new { workstationId = drill, operationIds = Array.Empty<Guid>() },
            new { workstationId = lathe, operationIds = new[] { latheOps[2], latheOps[0] } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = (await response.JsonAsync()).EnumerateArray().ToList();

        Assert.Equal(["مثقب", "خشنة", "قص"], Names(added)); // S4: no ticks = the station's name
        Assert.Equal([drill, lathe, lathe], added.Select(o => o.GetProperty("workstationId").GetGuid()));
        var first = existing.GetProperty("sequence").GetInt32();
        Assert.Equal([first + 10, first + 20, first + 30], added.Select(o => o.GetProperty("sequence").GetInt32()));
        Assert.All(added, o => Assert.Equal("internal", o.GetProperty("location").GetString()));
        Assert.Equal(30m, added[0].GetProperty("machineHourlyRate").GetDecimal());
        Assert.Equal(40m, added[1].GetProperty("machineHourlyRate").GetDecimal());
        Assert.Equal(20m, added[1].GetProperty("setupMinutes").GetDecimal());
        Assert.Equal(12m, added[1].GetProperty("runMinutesPerUnit").GetDecimal());

        // Dates chain: each starts the day after the previous one ends.
        var finish = DateOnly.Parse(existing.GetProperty("latestFinish").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
        foreach (var op in added)
        {
            var start = DateOnly.Parse(op.GetProperty("earliestStart").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(finish.AddDays(1), start);
            finish = DateOnly.Parse(op.GetProperty("latestFinish").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
        }

        var route = await (await admin.GetAsync(U($"/api/v1/nodes/{nodeId}/operations"))).JsonAsync();
        Assert.Equal(4, route.GetProperty("operations").GetArrayLength());
    }

    [Fact]
    public async Task S7_to_S10_what_cannot_be_added_is_refused_and_nothing_is_saved()
    {
        using var admin = await factory.AdminClientAsync();
        var line = await LineAsync(admin);
        var (station, ops) = await StationAsync(admin, Code("WS"), "محطة", 10, line, "أ");
        var (outside, outsideOps) = await StationAsync(admin, Code("WS"), "خارج الخط", 10, null, "ب");
        var (_, _, nodeId) = await MakeComponentAsync(admin);

        Assert.Equal("LineRoute.Empty", await (await FromLineAsync(admin, nodeId, line)).ProblemCodeAsync());
        Assert.Equal("LineRoute.StationNotInLine", await (await FromLineAsync(admin, nodeId, line, new { workstationId = outside, operationIds = Array.Empty<Guid>() })).ProblemCodeAsync());
        Assert.Equal(
            "LineRoute.OperationNotInStation",
            await (await FromLineAsync(admin, nodeId, line, new { workstationId = station, operationIds = new[] { outsideOps[0] } })).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await FromLineAsync(admin, nodeId, Guid.NewGuid(), new { workstationId = station, operationIds = Array.Empty<Guid>() })).StatusCode);

        // A valid station followed by a bad one: nothing of the request is saved (S5).
        var mixed = await FromLineAsync(admin, nodeId, line,
            new { workstationId = station, operationIds = new[] { ops[0] } },
            new { workstationId = outside, operationIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mixed.StatusCode);
        var route = await (await admin.GetAsync(U($"/api/v1/nodes/{nodeId}/operations"))).JsonAsync();
        Assert.Equal(0, route.GetProperty("operations").GetArrayLength());

        // S7: a component that is not made has no route.
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (undecided, _, _) = await Bom.BomApi.AddAsync(admin, rootId);
        Assert.Equal(
            "Operation.NotMakeComponent",
            await (await FromLineAsync(admin, undecided, line, new { workstationId = station, operationIds = Array.Empty<Guid>() })).ProblemCodeAsync());
    }

    [Fact]
    public async Task Reading_needs_production_view_and_writing_needs_routing_edit()
    {
        using var admin = await factory.AdminClientAsync();
        var line = await LineAsync(admin);
        var (station, ops) = await StationAsync(admin, Code("WS"), "محطة", 10, line, "أ");
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var (roleId, _) = await CreateRoleAsync(admin, Permissions.ProductionView);
        var (_, email, _) = await CreateEmployeeAsync(admin, roleId);
        using var viewer = await factory.SignedInClientAsync(email, "First12345");

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/production/lines/{line}/stations"))).StatusCode);
        Assert.Single(await StationOperationsAsync(viewer, station));
        Assert.Equal(HttpStatusCode.Forbidden, (await AddStationOperationAsync(viewer, station, "x")).StatusCode);
        var etag = await ETagOfAsync(admin, $"/api/v1/station-operations/{ops[0]}");
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(viewer, HttpMethod.Delete, $"/api/v1/station-operations/{ops[0]}", etag)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await FromLineAsync(viewer, nodeId, line, new { workstationId = station, operationIds = Array.Empty<Guid>() })).StatusCode);
    }

    [Fact]
    public async Task The_standard_stations_are_there_and_what_the_user_deletes_does_not_come_back()
    {
        using var admin = await factory.AdminClientAsync();
        var all = (await (await admin.GetAsync(U("/api/v1/station-operations"))).JsonAsync()).EnumerateArray().ToList();
        int Count(string code) => all.Count(o => o.GetProperty("workstationCode").GetString() == code);

        Assert.Equal(16, Count("ST-FORM"));
        Assert.Equal(15, Count("ST-MACH"));
        Assert.Equal(13, Count("ST-HEAT"));
        Assert.Equal(14, Count("ST-SURF"));
        var form = all.Where(o => o.GetProperty("workstationCode").GetString() == "ST-FORM").ToList();
        Assert.Equal("القطع بالليزر", form[0].GetProperty("name").GetString());
        Assert.Equal("إزالة الإجهادات والتقويم بعد اللحام", form[^1].GetProperty("name").GetString());

        // Delete one standard operation, seed again: it stays deleted and nothing is doubled.
        var laser = form[0].GetProperty("id").GetGuid();
        var etag = await ETagOfAsync(admin, $"/api/v1/station-operations/{laser}");
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/station-operations/{laser}", etag)).StatusCode);
        await StandardStationsSeeder.SeedAsync(factory.Services, factory.Services.GetRequiredService<IConfiguration>());

        var after = (await (await admin.GetAsync(U("/api/v1/station-operations"))).JsonAsync()).EnumerateArray().ToList();
        Assert.Equal(15, after.Count(o => o.GetProperty("workstationCode").GetString() == "ST-FORM"));
        Assert.DoesNotContain(after, o => o.GetProperty("id").GetGuid() == laser);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await db.Workstations.CountAsync(w => w.Code == "ST-SURF"));
    }

    [Fact]
    public async Task A_line_has_a_kind_and_an_optional_generated_code_and_a_unique_name()
    {
        using var admin = await factory.AdminClientAsync();
        var name = Unique("مقاول");

        // Kind is text (internal / external); omitted = internal; a blank code is generated as LINE-nnn.
        var created = await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { name, kind = "external" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.JsonAsync();
        Assert.Equal("external", body.GetProperty("kind").GetString());
        Assert.Matches("^LINE-\\d{3,}$", body.GetProperty("code").GetString());
        var id = body.GetProperty("id").GetGuid();
        var plain = await (await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { name = Unique("داخلي") })).JsonAsync();
        Assert.Equal("internal", plain.GetProperty("kind").GetString());
        Assert.NotEqual(body.GetProperty("code").GetString(), plain.GetProperty("code").GetString());

        var listed = (await (await admin.GetAsync(U("/api/v1/production/lines"))).JsonAsync()).EnumerateArray().Single(l => l.GetProperty("id").GetGuid() == id);
        Assert.Equal("external", listed.GetProperty("kind").GetString());

        // The name is unique over all lines, ignoring spaces and case.
        var again = await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { name = "  " + name.ToUpperInvariant() + " " });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("Line.NameTaken", await again.ProblemCodeAsync());
        Assert.Equal("Line.CodeTaken", await (await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { code = body.GetProperty("code").GetString(), name = Unique("آخر") })).ProblemCodeAsync());

        // An update with no code keeps it, can change the kind, and keeps its own name without clashing.
        var saved = await SendAsync(admin, HttpMethod.Put, $"/api/v1/production/lines/{id}", created.Headers.ETag!, new { name, kind = "internal" });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var savedBody = await saved.JsonAsync();
        Assert.Equal(body.GetProperty("code").GetString(), savedBody.GetProperty("code").GetString());
        Assert.Equal("internal", savedBody.GetProperty("kind").GetString());
        var clash = await SendAsync(admin, HttpMethod.Put, $"/api/v1/production/lines/{id}", saved.Headers.ETag!, new { name = plain.GetProperty("name").GetString() });
        Assert.Equal("Line.NameTaken", await clash.ProblemCodeAsync());

        // Kind omitted on update = unchanged.
        var external = await SendAsync(admin, HttpMethod.Put, $"/api/v1/production/lines/{id}", saved.Headers.ETag!, new { name, kind = "external" });
        Assert.Equal("external", (await external.JsonAsync()).GetProperty("kind").GetString());
        var kept = await SendAsync(admin, HttpMethod.Put, $"/api/v1/production/lines/{id}", external.Headers.ETag!, new { name = Unique("مقاول") });
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        Assert.Equal("external", (await kept.JsonAsync()).GetProperty("kind").GetString());
    }

    [Fact]
    public async Task A_station_code_is_optional_and_its_name_is_unique_within_its_line_only()
    {
        using var admin = await factory.AdminClientAsync();
        var line = await LineAsync(admin);
        var otherLine = await LineAsync(admin);
        var department = await AnyDepartmentIdAsync(admin);
        Task<HttpResponseMessage> Create(string name, Guid? lineId) =>
            admin.PostAsJsonAsync(U("/api/v1/workstations"), new { name, hourlyRate = 0, departmentId = department, lineId });

        var first = await Create("  مخرطة  ", line);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstBody = await first.JsonAsync();
        Assert.Matches("^WS-\\d{3,}$", firstBody.GetProperty("code").GetString());
        Assert.Equal("مخرطة", firstBody.GetProperty("name").GetString());

        var dup = await Create("مخرطة", line);
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        Assert.Equal("Workstation.NameTaken", await dup.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.Created, (await Create("مخرطة", otherLine)).StatusCode); // another line: fine

        // Moving a station into a line that has its name is refused; an edit with no code keeps the code.
        var loose = await Create(Unique("طليقة"), null);
        var looseBody = await loose.JsonAsync();
        var kept = await SendAsync(admin, HttpMethod.Put, $"/api/v1/workstations/{looseBody.GetProperty("id").GetGuid()}", loose.Headers.ETag!, new { name = looseBody.GetProperty("name").GetString(), departmentId = department });
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        Assert.Equal(looseBody.GetProperty("code").GetString(), (await kept.JsonAsync()).GetProperty("code").GetString());
        var clash = await SendAsync(admin, HttpMethod.Put, $"/api/v1/workstations/{looseBody.GetProperty("id").GetGuid()}", kept.Headers.ETag!, new { name = "مخرطة", departmentId = department, lineId = line });
        Assert.Equal("Workstation.NameTaken", await clash.ProblemCodeAsync());
    }

    [Fact]
    public async Task A_station_operation_name_is_unique_within_its_station_and_a_copy_skips_names_the_station_has()
    {
        using var admin = await factory.AdminClientAsync();
        var (station, ops) = await StationAsync(admin, Code("WS"), "مصدر", 10, null, "قص", "ثني");
        var (target, targetOps) = await StationAsync(admin, Code("WS"), "هدف", 10, null, "قص");

        var dup = await AddStationOperationAsync(admin, station, " قص ");
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        Assert.Equal("StationOperation.NameTaken", await dup.ProblemCodeAsync());

        // Renaming onto a sibling's name, and moving into a station that has the name, are refused.
        var etag = await ETagOfAsync(admin, $"/api/v1/station-operations/{ops[1]}");
        var rename = await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{ops[1]}", etag, new { workstationId = station, name = "قص" });
        Assert.Equal("StationOperation.NameTaken", await rename.ProblemCodeAsync());
        var move = await SendAsync(admin, HttpMethod.Put, $"/api/v1/station-operations/{ops[0]}", await ETagOfAsync(admin, $"/api/v1/station-operations/{ops[0]}"), new { workstationId = target, name = "قص" });
        Assert.Equal("StationOperation.NameTaken", await move.ProblemCodeAsync());

        // Copy: «قص» is already on the target, so only «ثني» is added; copying only names it has adds nothing.
        var copied = await admin.PostAsJsonAsync(U("/api/v1/station-operations/copy"), new { workstationId = target, operationIds = new[] { ops[0], ops[1] } });
        Assert.Equal(HttpStatusCode.Created, copied.StatusCode);
        Assert.Equal(["ثني"], Names((await copied.JsonAsync()).EnumerateArray()));
        Assert.Equal(["قص", "ثني"], Names(await StationOperationsAsync(admin, target)));
        var none = await admin.PostAsJsonAsync(U("/api/v1/station-operations/copy"), new { workstationId = target, operationIds = new[] { ops[0], ops[1] } });
        Assert.Equal(HttpStatusCode.Created, none.StatusCode);
        Assert.Equal(0, (await none.JsonAsync()).GetArrayLength());
        Assert.Equal(2, (await StationOperationsAsync(admin, target)).Count);
        Assert.Single(targetOps);
    }

    [Fact]
    public async Task An_external_line_builds_external_operations_named_after_the_contractor()
    {
        using var admin = await factory.AdminClientAsync();
        var name = Unique("مقاول خارجي");
        var line = (await (await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { name, kind = "external" })).JsonAsync()).GetProperty("id").GetGuid();
        var (station, ops) = await StationAsync(admin, Code("WS"), "ورشة المقاول", 25, line, "طلاء", "تجميع");
        var (_, _, nodeId) = await MakeComponentAsync(admin);

        var response = await FromLineAsync(admin, nodeId, line, new { workstationId = station, operationIds = new[] { ops[0] } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = (await response.JsonAsync()).EnumerateArray().Single();
        Assert.Equal("طلاء", added.GetProperty("name").GetString());
        Assert.Equal("external", added.GetProperty("location").GetString());
        Assert.Equal(name, added.GetProperty("subcontractor").GetString());
        Assert.Equal(0m, added.GetProperty("machineHourlyRate").GetDecimal());
        Assert.Equal(station, added.GetProperty("workstationId").GetGuid());
    }
}
