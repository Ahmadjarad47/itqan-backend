using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Production.ProductionApi;

namespace Erp101.IntegrationTests.Production;

/// <summary>The acceptance scenarios of docs/modules/12-routing-lines.md §8.</summary>
[Collection(ApiCollection.Name)]
public sealed class LinesAndPricesTests(ApiFactory factory)
{
    private static string Code(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..14];

    /// <summary>Names of lines and stations are unique, and the test database is shared, so every test brings its own.</summary>
    private static string Unique(string name) => $"{name} {Guid.NewGuid():N}"[..(name.Length + 9)];

    private static async Task<(Guid Id, EntityTagHeaderValue ETag, JsonElement Body)> StationAsync(
        HttpClient admin, decimal rate, Guid? lineId = null)
    {
        var response = await admin.PostAsJsonAsync(U("/api/v1/workstations"), new
        {
            code = Code("WS"), name = Unique("محطة"), hourlyRate = rate, departmentId = await AnyDepartmentIdAsync(admin), lineId,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), response.Headers.ETag!, body);
    }

    private static async Task<HttpResponseMessage> AddRateAsync(HttpClient admin, Guid station, EntityTagHeaderValue etag, decimal rate, string date) =>
        await SendAsync(admin, HttpMethod.Post, $"/api/v1/workstations/{station}/rates", etag, new { rate, effectiveFrom = date });

    private static async Task<decimal> OperationCostAsync(HttpClient admin, Guid projectId, Guid nodeId)
    {
        var items = (await PoolAsync(admin, projectId)).GetProperty("items").EnumerateArray();
        return items.Single(i => i.GetProperty("nodeId").GetGuid() == nodeId).GetProperty("operationCost").GetDecimal();
    }

    [Fact]
    public async Task L1_lines_are_added_by_the_user_and_a_line_with_stations_stays()
    {
        using var admin = await factory.AdminClientAsync();
        var code = Code("LINE");
        var created = await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { code, name = Unique("خط تجميع") });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var line = (await created.JsonAsync()).GetProperty("id").GetGuid();

        Assert.Equal("Line.CodeTaken", await (await admin.PostAsJsonAsync(U("/api/v1/production/lines"), new { code, name = Unique("x") })).ProblemCodeAsync());

        var (station, _, body) = await StationAsync(admin, 20, line);
        Assert.Equal(line, body.GetProperty("lineId").GetGuid());
        var listed = (await (await admin.GetAsync(U("/api/v1/production/lines"))).JsonAsync()).EnumerateArray().Single(l => l.GetProperty("id").GetGuid() == line);
        Assert.Equal(1, listed.GetProperty("workstationCount").GetInt32());

        var refused = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/production/lines/{line}", await ETagOfAsync(admin, $"/api/v1/production/lines/{line}"));
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Line.InUse", await refused.ProblemCodeAsync());

        // Moving the station out of the line (or to none) frees it.
        var stationEtag = await ETagOfAsync(admin, $"/api/v1/workstations/{station}");
        var moved = await SendAsync(admin, HttpMethod.Put, $"/api/v1/workstations/{station}", stationEtag, new
        {
            code = body.GetProperty("code").GetString(), name = Unique("محطة"), departmentId = body.GetProperty("departmentId").GetGuid(), lineId = (Guid?)null,
        });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/production/lines/{line}", await ETagOfAsync(admin, $"/api/v1/production/lines/{line}"))).StatusCode);
    }

    [Fact]
    public async Task L2_L5_an_operation_keeps_the_price_it_was_saved_with_when_the_station_price_changes()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, nodeId) = await MakeComponentAsync(admin);
        var (station, etag, _) = await StationAsync(admin, 60);

        // Chosen without a price: the station's price of today is copied (L4).
        var (first, firstEtag, firstBody) = await AddOpAsync(admin, nodeId, new { workstationId = station, setupMinutes = 0, runMinutesPerUnit = 60 });
        Assert.Equal(60m, firstBody.GetProperty("machineHourlyRate").GetDecimal());
        var before = await OperationCostAsync(admin, projectId, nodeId);

        // A new price from today: the old operation does not change, the next one takes the new price.
        Assert.Equal(HttpStatusCode.OK, (await AddRateAsync(admin, station, etag, 90, Iso(Today))).StatusCode);
        var detail = await (await admin.GetAsync(U($"/api/v1/workstations/{station}"))).JsonAsync();
        Assert.Equal(90m, detail.GetProperty("hourlyRate").GetDecimal());
        Assert.Equal(2, detail.GetProperty("rates").GetArrayLength());

        Assert.Equal(before, await OperationCostAsync(admin, projectId, nodeId));
        var (_, _, second) = await AddOpAsync(admin, nodeId, new { workstationId = station, setupMinutes = 0, runMinutesPerUnit = 60 });
        Assert.Equal(90m, second.GetProperty("machineHourlyRate").GetDecimal());

        // Saving the first operation again with the same station keeps its price (L5).
        var current = await GetOperationAsync(admin, first);
        var saved = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{first}", firstEtag, UpdateBody(current, new { workstationId = station }));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(60m, (await saved.JsonAsync()).GetProperty("machineHourlyRate").GetDecimal());
    }

    [Fact]
    public async Task L3_a_future_price_waits_for_its_date_and_a_price_in_force_stays()
    {
        using var admin = await factory.AdminClientAsync();
        var (station, etag, _) = await StationAsync(admin, 50);
        var later = Iso(Today.AddDays(30));

        var added = await AddRateAsync(admin, station, etag, 75, later);
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        var body = await added.JsonAsync();
        Assert.Equal(50m, body.GetProperty("hourlyRate").GetDecimal()); // not in force yet
        var next = added.Headers.ETag!;

        Assert.Equal("Workstation.RateDateTaken", await (await AddRateAsync(admin, station, next, 80, later)).ProblemCodeAsync());

        var rates = body.GetProperty("rates").EnumerateArray().ToList();
        var inForce = rates.Single(r => r.GetProperty("inForce").GetBoolean()).GetProperty("id").GetGuid();
        var future = rates.Single(r => !r.GetProperty("inForce").GetBoolean()).GetProperty("id").GetGuid();

        var locked = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/workstations/{station}/rates/{inForce}", next);
        Assert.Equal("Workstation.RateLocked", await locked.ProblemCodeAsync());
        var removed = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/workstations/{station}/rates/{future}", next);
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);
        Assert.Single((await removed.JsonAsync()).GetProperty("rates").EnumerateArray());
    }

    [Fact]
    public async Task L6_L7_L7b_a_floor_operation_costs_by_the_hour_or_as_a_lump_sum()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, nodeId) = await MakeComponentAsync(admin);

        // No station, prices typed in: setup 0, run 60 min at 30 + 20 an hour = 50 a unit.
        await AddOpAsync(admin, nodeId, new { setupMinutes = 0, runMinutesPerUnit = 60, machineHourlyRate = 30, workerHourlyRate = 20 });
        Assert.Equal(50m, await OperationCostAsync(admin, projectId, nodeId));

        // A lump sum replaces the whole cost, and it must be given.
        var missing = await AddOperationAsync(admin, nodeId, new { costMode = "lump" });
        Assert.Equal("Operation.LumpCostRequired", await missing.ProblemCodeAsync());
        await AddOpAsync(admin, nodeId, new { costMode = "lump", lumpUnitCost = 75, setupMinutes = 999, runMinutesPerUnit = 999 });
        Assert.Equal(125m, await OperationCostAsync(admin, projectId, nodeId));
    }

    [Fact]
    public async Task L8_another_part_of_the_company_is_costed_like_a_contractor()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, nodeId) = await MakeComponentAsync(admin);

        await AddOpAsync(admin, nodeId, new { location = "company", subcontractor = "قسم الصيانة", externalUnitCost = 40 });
        await AddOpAsync(admin, nodeId, new { location = "external", subcontractor = "ورشة خارجية", externalUnitCost = 15 });

        Assert.Equal(55m, await OperationCostAsync(admin, projectId, nodeId));
    }

    [Fact]
    public async Task L10_L11_consecutive_operations_at_one_party_are_priced_as_one_group()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, nodeId) = await MakeComponentAsync(admin);
        var ids = new List<Guid>();
        foreach (var (sequence, party) in new[] { (20, "ورشة أ"), (30, "ورشة أ"), (40, "ورشة أ"), (50, "ورشة ب") })
        {
            ids.Add((await AddOpAsync(admin, nodeId, new { sequence, location = "external", subcontractor = party, externalUnitCost = 40 })).Id);
        }

        var Path = $"/api/v1/nodes/{nodeId}/operation-groups";
        Assert.Equal("OperationGroup.NotConsecutive", await (await admin.PostAsJsonAsync(U(Path), new { operationIds = new[] { ids[0], ids[2] }, unitCost = 60 })).ProblemCodeAsync());
        Assert.Equal("OperationGroup.DifferentPlace", await (await admin.PostAsJsonAsync(U(Path), new { operationIds = new[] { ids[2], ids[3] }, unitCost = 60 })).ProblemCodeAsync());
        Assert.Equal("Validation.Failed", await (await admin.PostAsJsonAsync(U(Path), new { operationIds = new[] { ids[0] }, unitCost = 60 })).ProblemCodeAsync());
        Assert.Equal("OperationGroup.TooFew", await (await admin.PostAsJsonAsync(U(Path), new { operationIds = new[] { ids[0], Guid.NewGuid() }, unitCost = 60 })).ProblemCodeAsync());

        var created = await admin.PostAsJsonAsync(U(Path), new { operationIds = new[] { ids[0], ids[1] }, unitCost = 60 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var group = await created.JsonAsync();
        Assert.Equal(2, group.GetProperty("operationIds").GetArrayLength());
        Assert.Equal("OperationGroup.AlreadyGrouped", await (await admin.PostAsJsonAsync(U(Path), new { operationIds = new[] { ids[1], ids[2] }, unitCost = 60 })).ProblemCodeAsync());

        // 60 for the group instead of 40 + 40, then the other two: 40 + 40.
        Assert.Equal(60m + 40m + 40m, await OperationCostAsync(admin, projectId, nodeId));
        var route = await (await admin.GetAsync(U($"/api/v1/nodes/{nodeId}/operations"))).JsonAsync();
        Assert.Single(route.GetProperty("groups").EnumerateArray());

        // Changing its price, then taking it apart prices each operation alone again.
        var groupId = group.GetProperty("id").GetGuid();
        var repriced = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operation-groups/{groupId}", created.Headers.ETag!, new { unitCost = 70 });
        Assert.Equal(HttpStatusCode.OK, repriced.StatusCode);
        Assert.Equal(70m + 40m + 40m, await OperationCostAsync(admin, projectId, nodeId));
        var apart = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/operation-groups/{groupId}", repriced.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NoContent, apart.StatusCode);
        Assert.Equal(160m, await OperationCostAsync(admin, projectId, nodeId));
    }

    [Fact]
    public async Task L12_L13_a_change_that_breaks_a_group_is_refused_and_a_group_left_with_one_operation_dissolves()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, nodeId) = await MakeComponentAsync(admin);
        var a = await AddOpAsync(admin, nodeId, new { sequence = 20, location = "external", subcontractor = "ورشة أ", externalUnitCost = 40 });
        var b = await AddOpAsync(admin, nodeId, new { sequence = 30, location = "external", subcontractor = "ورشة أ", externalUnitCost = 40 });
        var created = await admin.PostAsJsonAsync(U($"/api/v1/nodes/{nodeId}/operation-groups"), new { operationIds = new[] { a.Id, b.Id }, unitCost = 60 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        // Another party for one member, or an operation between them: refused (L12).
        // (Joining a group changed the operations, so their versions are read again.)
        var bEtag = await ETagOfAsync(admin, $"/api/v1/operations/{b.Id}");
        var changed = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{b.Id}", bEtag, UpdateBody(b.Body, new { subcontractor = "ورشة ثانية" }));
        Assert.Equal("OperationGroup.WouldBreak", await changed.ProblemCodeAsync());
        var between = await AddOperationAsync(admin, nodeId, new { sequence = 25, location = "internal" });
        Assert.Equal("OperationGroup.WouldBreak", await between.ProblemCodeAsync());

        // Deleting one of two members leaves one operation: the group goes (L13) and it is priced alone.
        var removed = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/operations/{a.Id}", await ETagOfAsync(admin, $"/api/v1/operations/{a.Id}"));
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        var left = await GetOperationAsync(admin, b.Id);
        Assert.Equal(JsonValueKind.Null, left.GetProperty("groupId").ValueKind);
        Assert.Equal(40m, await OperationCostAsync(admin, projectId, nodeId));
    }

    [Fact]
    public async Task Writes_need_routing_edit_and_reads_production_view()
    {
        using var admin = await factory.AdminClientAsync();
        var (roleId, _) = await CreateRoleAsync(admin, Permissions.ProductionView);
        var (_, email, _) = await CreateEmployeeAsync(admin, roleId);
        using var viewer = await factory.SignedInClientAsync(email, "First12345");

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/production/lines"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(U("/api/v1/production/lines"), new { code = Code("LINE"), name = "x" })).StatusCode);
        var (station, etag, _) = await StationAsync(admin, 10);
        var denied = await SendAsync(viewer, HttpMethod.Post, $"/api/v1/workstations/{station}/rates", etag, new { rate = 5, effectiveFrom = Iso(Today.AddDays(9)) });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    /// <summary>The full plan of <paramref name="operation"/> with some fields replaced (an anonymous object of the changes).</summary>
    private static Dictionary<string, object?> UpdateBody(JsonElement operation, object changes)
    {
        var body = new Dictionary<string, object?>
        {
            ["sequence"] = operation.GetProperty("sequence").GetInt32(),
            ["name"] = operation.GetProperty("name").GetString(),
            ["description"] = "",
            ["location"] = JsonNamingLocation(operation.GetProperty("location")),
            ["workstationId"] = operation.GetProperty("workstationId").ValueKind == JsonValueKind.Null ? null : operation.GetProperty("workstationId").GetGuid(),
            ["departmentId"] = null,
            ["companyHourlyRate"] = 0,
            ["subcontractor"] = operation.GetProperty("subcontractor").GetString(),
            ["externalUnitCost"] = operation.GetProperty("externalUnitCost").GetDecimal(),
            ["earliestStart"] = operation.GetProperty("earliestStart").GetString(),
            ["latestFinish"] = operation.GetProperty("latestFinish").GetString(),
            ["plannedHours"] = operation.GetProperty("plannedHours").GetDecimal(),
            ["setupMinutes"] = operation.GetProperty("setupMinutes").GetDecimal(),
            ["runMinutesPerUnit"] = operation.GetProperty("runMinutesPerUnit").GetDecimal(),
            ["instructions"] = "",
            ["inputs"] = Array.Empty<object>(),
            ["consumables"] = Array.Empty<object>(),
        };
        foreach (var property in changes.GetType().GetProperties())
        {
            body[char.ToLowerInvariant(property.Name[0]) + property.Name[1..]] = property.GetValue(changes);
        }

        return body;
    }

    private static string? JsonNamingLocation(JsonElement location) => location.GetString();
}
