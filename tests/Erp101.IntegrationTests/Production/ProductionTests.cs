using System.Net;
using System.Net.Http.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Production.ProductionApi;

namespace Erp101.IntegrationTests.Production;

/// <summary>Spec 04 §7: scenarios 1–12 and rules R1–R14.</summary>
[Collection(ApiCollection.Name)]
public sealed class ProductionTests(ApiFactory factory)
{
    private static readonly Guid AtlProject = new("01970000-0000-7000-8005-000000000001");

    [Fact]
    public async Task Demo_seed_has_the_front_end_workstations_and_routes()
    {
        using var admin = await factory.AdminClientAsync();

        var stations = await (await admin.GetAsync(U("/api/v1/workstations"))).JsonAsync();
        var laser = stations.EnumerateArray().Single(s => s.GetProperty("code").GetString() == "WS-LZR-01");
        var pool = await PoolAsync(admin, AtlProject);
        var items = pool.GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("code").GetString()!);
        var frameRoute = await (await admin.GetAsync(U($"/api/v1/nodes/{items["ATL-1.1"].GetProperty("nodeId").GetGuid()}/operations"))).JsonAsync();

        Assert.True(stations.GetArrayLength() >= 11);
        Assert.Equal("قسم القص بالليزر", laser.GetProperty("departmentName").GetString());
        Assert.Equal(45m, laser.GetProperty("hourlyRate").GetDecimal());
        Assert.Equal("done", items["ATL-1.1.1"].GetProperty("state").GetString());
        Assert.Equal("late", items["ATL-1.2"].GetProperty("state").GetString());
        Assert.Equal(4, frameRoute.GetProperty("operations").GetArrayLength());
        Assert.Equal(2, frameRoute.GetProperty("operations")[0].GetProperty("inputs").GetArrayLength());
        Assert.Equal(3m, frameRoute.GetProperty("lotSize").GetDecimal()); // ATL-200 makes 3, one frame base each
    }

    [Fact]
    public async Task S1_production_view_reads_but_cannot_write()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var (roleId, _) = await CreateRoleAsync(admin, Permissions.ProductionView);
        var (_, email, _) = await CreateEmployeeAsync(admin, roleId);
        using var viewer = await factory.SignedInClientAsync(email, "First12345");

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/workstations"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/production/pool"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/production/schedule"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/nodes/{nodeId}/operations"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddOperationAsync(viewer, nodeId)).StatusCode);
        var station = await viewer.PostAsJsonAsync(U("/api/v1/workstations"), new
        {
            code = "WS-X", name = "x", hourlyRate = 1, departmentId = await AnyDepartmentIdAsync(admin),
        });
        Assert.Equal(HttpStatusCode.Forbidden, station.StatusCode);
    }

    [Fact]
    public async Task S1b_production_view_opens_the_route_page_but_sees_no_costs()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, nodeId) = await MakeComponentAsync(admin);
        await AddOpAsync(admin, nodeId);
        var (roleId, _) = await CreateRoleAsync(admin, Permissions.ProductionView);
        var (_, email, _) = await CreateEmployeeAsync(admin, roleId);
        using var viewer = await factory.SignedInClientAsync(email, "First12345");

        // The route page reads the component, its project, tree, figures and drawings (the operator saw "component not found").
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/nodes/{nodeId}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/projects/{projectId}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/projects/{projectId}/tree"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/projects/{projectId}/costing"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/files?ownerType=bom-node&ownerId={nodeId}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U($"/api/v1/folders?ownerType=bom-node&ownerId={nodeId}"))).StatusCode);
        // ...but still not the project lists, nor anything to change.
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync(U("/api/v1/projects"))).StatusCode);

        var seen = (await PoolAsync(viewer, projectId)).GetProperty("items").EnumerateArray().Single(i => i.GetProperty("nodeId").GetGuid() == nodeId);
        var full = (await PoolAsync(admin, projectId)).GetProperty("items").EnumerateArray().Single(i => i.GetProperty("nodeId").GetGuid() == nodeId);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, seen.GetProperty("operationCost").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Number, full.GetProperty("operationCost").ValueKind);
    }

    [Fact]
    public async Task S2_new_operations_follow_the_last_one_R2_R6()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, nodeId) = await MakeComponentAsync(admin);

        var (_, _, first) = await AddOpAsync(admin, nodeId);
        var (_, _, second) = await AddOpAsync(admin, nodeId);

        Assert.Equal(10, first.GetProperty("sequence").GetInt32());
        Assert.Equal("عملية جديدة", first.GetProperty("name").GetString());
        Assert.Equal(Iso(Today), first.GetProperty("earliestStart").GetString());
        Assert.Equal(Iso(Today.AddDays(2)), first.GetProperty("latestFinish").GetString());
        Assert.Equal(20, second.GetProperty("sequence").GetInt32());
        Assert.Equal(Iso(Today.AddDays(3)), second.GetProperty("earliestStart").GetString());
        Assert.Equal(8m, second.GetProperty("plannedHours").GetDecimal());
        Assert.Equal("pending", second.GetProperty("qcStatus").GetString());
    }

    [Fact]
    public async Task S3_only_make_components_get_operations_R1()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (undecided, _, etag) = await Bom.BomApi.AddAsync(admin, rootId);

        var forUndecided = await AddOperationAsync(admin, undecided);
        await DecideAsync(admin, undecided, etag, "buy");
        var forBuy = await AddOperationAsync(admin, undecided);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, forUndecided.StatusCode);
        Assert.Equal("Operation.NotMakeComponent", await forUndecided.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, forBuy.StatusCode);
    }

    [Fact]
    public async Task S3b_assembled_components_get_operations_and_join_the_pool()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (nodeId, _, etag) = await Bom.BomApi.AddAsync(admin, rootId);

        var decided = await DecideAsync(admin, nodeId, etag, "assemble");
        var operation = await AddOperationAsync(admin, nodeId);
        var node = await (await admin.GetAsync(U($"/api/v1/nodes/{nodeId}"))).JsonAsync();
        var pool = (await PoolAsync(admin, projectId)).GetProperty("items").EnumerateArray();

        Assert.Equal(HttpStatusCode.OK, decided.StatusCode);
        Assert.Equal("assemble", node.GetProperty("decision").GetString());
        Assert.Equal(HttpStatusCode.Created, operation.StatusCode);
        Assert.Contains(pool, i => i.GetProperty("nodeId").GetGuid() == nodeId);
    }

    [Fact]
    public async Task S4_duplicate_sequence_and_a_reversed_window_are_refused_R2_R3()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        await AddOpAsync(admin, nodeId);

        var duplicate = await AddOperationAsync(admin, nodeId, new { sequence = 10 });
        var reversed = await AddOperationAsync(admin, nodeId, new { earliestStart = Iso(Today.AddDays(5)), latestFinish = Iso(Today) });
        var negative = await AddOperationAsync(admin, nodeId, new { plannedHours = -1 });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("Operation.SequenceTaken", await duplicate.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, negative.StatusCode);
    }

    [Fact]
    public async Task S5_completing_late_is_not_on_time_and_undoing_clears_the_finish_R7()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var (id, etag, _) = await AddOpAsync(admin, nodeId, new { earliestStart = Iso(Today.AddDays(-5)), latestFinish = Iso(Today.AddDays(-1)) });

        var completed = await CompleteAsync(admin, id, etag);
        var body = await completed.JsonAsync();
        var undone = await (await CompleteAsync(admin, id, completed.Headers.ETag!, completed: false)).JsonAsync();

        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        Assert.True(body.GetProperty("completed").GetBoolean());
        Assert.Equal(100m, body.GetProperty("progressPercent").GetDecimal());
        Assert.Equal(Iso(Today), body.GetProperty("actualFinish").GetString());
        Assert.False(body.GetProperty("onTime").GetBoolean());
        Assert.False(undone.GetProperty("completed").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, undone.GetProperty("actualFinish").ValueKind);
    }

    [Fact]
    public async Task S6_quality_rejection_sends_the_route_back_R9()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var ids = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            var (id, etag, _) = await AddOpAsync(admin, nodeId);
            Assert.Equal(HttpStatusCode.OK, (await CompleteAsync(admin, id, etag)).StatusCode);
            ids.Add(id);
        }

        var thirdETag = await ETagOfAsync(admin, $"/api/v1/operations/{ids[2]}");
        var invalid = await SendAsync(admin, HttpMethod.Post, $"/api/v1/operations/{ids[2]}/qc/reject", thirdETag, new { reworkSequence = 40, note = "x" });
        var rejected = await SendAsync(admin, HttpMethod.Post, $"/api/v1/operations/{ids[2]}/qc/reject", thirdETag, new
        {
            reworkSequence = 20,
            note = "انحراف بالأبعاد",
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var first = await GetOperationAsync(admin, ids[0]);
        var second = await GetOperationAsync(admin, ids[1]);
        var third = await GetOperationAsync(admin, ids[2]);
        Assert.True(first.GetProperty("completed").GetBoolean());
        Assert.False(second.GetProperty("completed").GetBoolean());
        Assert.Equal(50m, second.GetProperty("progressPercent").GetDecimal());
        Assert.False(third.GetProperty("completed").GetBoolean());
        Assert.Equal("rejected", third.GetProperty("qcStatus").GetString());
        Assert.Equal(20, third.GetProperty("reworkSequence").GetInt32());

        var passed = await (await SendAsync(admin, HttpMethod.Post, $"/api/v1/operations/{ids[2]}/qc/pass", rejected.Headers.ETag!)).JsonAsync();
        Assert.Equal("passed", passed.GetProperty("qcStatus").GetString());
    }

    [Fact]
    public async Task S7_inputs_must_come_from_below_or_before_R10()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, nodeId) = await MakeComponentAsync(admin);
        var (child, _, _) = await Bom.BomApi.AddAsync(admin, nodeId);
        var (sibling, _, _) = await Bom.BomApi.AddAsync(admin, rootId);
        var (firstId, _, _) = await AddOpAsync(admin, nodeId);
        var (_, secondETag, second) = await AddOpAsync(admin, nodeId);
        var firstETag = await ETagOfAsync(admin, $"/api/v1/operations/{firstId}");
        var first = await GetOperationAsync(admin, firstId);

        var notBelow = await UpdateInputsAsync(admin, second, secondETag, new { kind = "component", refId = sibling, quantity = 1 });
        var later = await UpdateInputsAsync(admin, first, firstETag, new { kind = "operation", refId = second.GetProperty("id").GetGuid(), quantity = 1 });
        var valid = await UpdateInputsAsync(admin, second, secondETag,
            new { kind = "component", refId = child, quantity = 4 },
            new { kind = "operation", refId = firstId, quantity = 1 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, notBelow.StatusCode);
        Assert.Equal("Operation.InvalidInput", await notBelow.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, later.StatusCode);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Equal(2, (await valid.JsonAsync()).GetProperty("inputs").GetArrayLength());

        // Deleting the first operation drops the second's input that pointed at it.
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/operations/{firstId}", firstETag)).StatusCode);
        var after = await GetOperationAsync(admin, second.GetProperty("id").GetGuid());
        Assert.Equal("component", Assert.Single(after.GetProperty("inputs").EnumerateArray()).GetProperty("kind").GetString());
    }

    [Fact]
    public async Task S8_the_pool_gives_each_state_and_filters_R14()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, done) = await MakeComponentAsync(admin);
        var (doneOp, doneETag, _) = await AddOpAsync(admin, done);
        await CompleteAsync(admin, doneOp, doneETag);

        var (late, _, lateETag) = await Bom.BomApi.AddAsync(admin, rootId);
        await DecideAsync(admin, late, lateETag, "make");
        await AddOpAsync(admin, late, new { earliestStart = Iso(Today.AddDays(-5)), latestFinish = Iso(Today.AddDays(-1)) });

        var (running, _, runningETag) = await Bom.BomApi.AddAsync(admin, rootId);
        await DecideAsync(admin, running, runningETag, "make");
        await AddOpAsync(admin, running);

        var pool = await PoolAsync(admin, projectId);
        var counts = pool.GetProperty("counts");
        var lateOnly = await PoolAsync(admin, projectId, "late");

        Assert.Equal(4, counts.GetProperty("all").GetInt32()); // the root is make and unplanned
        Assert.Equal(1, counts.GetProperty("unplanned").GetInt32());
        Assert.Equal(1, counts.GetProperty("done").GetInt32());
        Assert.Equal(1, counts.GetProperty("late").GetInt32());
        Assert.Equal(1, counts.GetProperty("running").GetInt32());
        Assert.Equal(late, Assert.Single(lateOnly.GetProperty("items").EnumerateArray()).GetProperty("nodeId").GetGuid());
        Assert.Equal(4, lateOnly.GetProperty("counts").GetProperty("all").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/production/pool?state=stuck"))).StatusCode);
    }

    [Fact]
    public async Task S9_the_schedule_returns_the_requested_window()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, nodeId) = await MakeComponentAsync(admin);
        var station = (await (await admin.GetAsync(U("/api/v1/workstations"))).JsonAsync())[0];
        await AddOpAsync(admin, nodeId, new { earliestStart = Iso(Today.AddDays(-10)), latestFinish = Iso(Today.AddDays(-8)) });
        await AddOpAsync(admin, nodeId, new
        {
            earliestStart = Iso(Today.AddDays(1)), latestFinish = Iso(Today.AddDays(3)), workstationId = station.GetProperty("id").GetGuid(),
        });

        var window = await (await admin.GetAsync(U($"/api/v1/production/schedule?projectId={projectId}&from={Iso(Today)}&to={Iso(Today.AddDays(7))}"))).JsonAsync();
        var all = await (await admin.GetAsync(U($"/api/v1/production/schedule?projectId={projectId}"))).JsonAsync();

        var bar = Assert.Single(window.EnumerateArray());
        Assert.Equal(20, bar.GetProperty("sequence").GetInt32());
        Assert.Equal(station.GetProperty("name").GetString(), bar.GetProperty("executor").GetString());
        Assert.Equal(2, all.GetArrayLength());
        Assert.True(all[0].GetProperty("late").GetBoolean());
    }

    [Fact]
    public async Task S10_deleting_a_component_takes_its_route_and_used_workstations_stay_R12_R13()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        // An empty department of its own, so its delete can only be refused because of the workstation.
        var newDepartment = await admin.PostAsJsonAsync(U("/api/v1/departments"), new { name = $"قسم {Guid.NewGuid():N}"[..30], icon = "cog" });
        var department = (await newDepartment.JsonAsync()).GetProperty("id").GetGuid();
        var created = await admin.PostAsJsonAsync(U("/api/v1/workstations"), new
        {
            code = $"WS-{Guid.NewGuid():N}"[..12], name = $"محطة اختبار {Guid.NewGuid():N}", hourlyRate = 12.5, departmentId = department,
        });
        var stationId = (await created.JsonAsync()).GetProperty("id").GetGuid();
        var (operationId, _, _) = await AddOpAsync(admin, nodeId, new { workstationId = stationId });

        var stationDelete = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/workstations/{stationId}", created.Headers.ETag!);
        var departmentDelete = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/departments/{department}",
            await ETagOfAsync(admin, $"/api/v1/departments/{department}"));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stationDelete.StatusCode);
        Assert.Equal("Workstation.InUse", await stationDelete.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.Conflict, departmentDelete.StatusCode);
        Assert.Equal("Department.HasProduction", await departmentDelete.ProblemCodeAsync());

        var nodeETag = await ETagOfAsync(admin, $"/api/v1/nodes/{nodeId}");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{nodeId}", nodeETag)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/operations/{operationId}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/workstations/{stationId}",
            await ETagOfAsync(admin, $"/api/v1/workstations/{stationId}"))).StatusCode);
    }

    [Fact]
    public async Task S11_a_stale_etag_is_refused_and_changes_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, nodeId) = await MakeComponentAsync(admin);
        var (id, etag, _) = await AddOpAsync(admin, nodeId);

        var progress = await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{id}/progress", etag, new
        {
            progressMode = "percent", progressPercent = 40, completedQuantity = 0, actualHours = 3, onTime = false, delayReason = "تأخر المواد",
        });
        var stale = await CompleteAsync(admin, id, etag);

        Assert.Equal(HttpStatusCode.OK, progress.StatusCode);
        Assert.Equal("تأخر المواد", (await progress.JsonAsync()).GetProperty("delayReason").GetString());
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(2, await db.Set<AuditLogEntry>().CountAsync(e => e.EntityId == id && e.Entity == "production.operations"));
    }
}
