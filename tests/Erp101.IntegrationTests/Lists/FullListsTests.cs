using System.Net;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Inventory.WarehouseLinksApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>
/// <c>?view=full</c> on the list endpoints: every item is the record <c>GET /{id}</c> returns, the envelopes, filters, paging and permissions
/// are the list's own, and the number of SQL statements does not grow with the number of rows (no N+1 at application start).
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class FullListsTests(ApiFactory factory)
{
    /// <summary>The most statements a full list may send, whatever its size (the manager task list, with its eight counts, sends 17; one query per row would be 40 or more for 20 rows).</summary>
    private const int StatementBudget = 24;

    // ---- roles --------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Roles_full_items_equal_the_single_role_and_cost_a_fixed_number_of_statements()
    {
        using var admin = await factory.AdminClientAsync();
        for (var i = 0; i < 6; i++)
        {
            await CreateRoleAsync(admin, i % 2 == 0 ? new[] { Permissions.ProjectsView, Permissions.BomEdit } : new[] { Permissions.InventoryView });
        }

        var summary = await OkAsync(admin, "/api/v1/roles");
        var full = await OkAsync(admin, "/api/v1/roles?view=full");

        Assert.Equal(summary.GetArrayLength(), full.GetArrayLength());
        Assert.Equal(Ids(summary), Ids(full)); // same order: built-in roles first, then by name
        Assert.True(summary[0].TryGetProperty("permissionCount", out _) && !summary[0].TryGetProperty("permissions", out _));
        Assert.True(full[0].TryGetProperty("permissions", out _) && full[0].TryGetProperty("version", out _));
        await AssertEqualToSingleAsync(admin, full.EnumerateArray(), "/api/v1/roles");
        await AssertSummaryUnchangedAsync(admin, "/api/v1/roles");
        await AssertBadViewAsync(admin, "/api/v1/roles");

        var before = await StatementsAsync(admin, "/api/v1/roles?view=full");
        for (var i = 0; i < 8; i++)
        {
            await CreateRoleAsync(admin, Permissions.TasksOwn);
        }

        var after = await StatementsAsync(admin, "/api/v1/roles?view=full");
        Assert.Equal(before, after);
        Assert.InRange(after, 1, StatementBudget);
    }

    // ---- materials ----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Materials_full_items_equal_the_single_card_with_the_same_paging_and_filters()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        for (var i = 0; i < 22; i++)
        {
            await MaterialAsync(admin, "fifo", (warehouse, shelves[i % 2], 5 + i, 2));
        }

        var scope = $"warehouseId={warehouse}";
        var full = await OkAsync(admin, $"/api/v1/materials?{scope}&view=full&pageSize=20");

        Assert.Equal(20, full.GetProperty("items").GetArrayLength());
        Assert.Equal((1, 20, 22, true), (full.GetProperty("page").GetInt32(), full.GetProperty("pageSize").GetInt32(), full.GetProperty("total").GetInt32(), full.GetProperty("hasNextPage").GetBoolean()));
        Assert.True(full.GetProperty("items")[0].TryGetProperty("locations", out var locations) && locations.GetArrayLength() == 1);
        await AssertEqualToSingleAsync(admin, full.GetProperty("items").EnumerateArray(), "/api/v1/materials");

        // Paging and filters behave like the list.
        var summaryPage2 = await OkAsync(admin, $"/api/v1/materials?{scope}&pageSize=20&page=2");
        var fullPage2 = await OkAsync(admin, $"/api/v1/materials?{scope}&view=full&pageSize=20&page=2");
        Assert.Equal(Ids(summaryPage2.GetProperty("items")), Ids(fullPage2.GetProperty("items")));
        Assert.Equal(2, fullPage2.GetProperty("items").GetArrayLength());
        Assert.False(fullPage2.GetProperty("hasNextPage").GetBoolean());
        var code = full.GetProperty("items")[3].GetProperty("code").GetString();
        var searched = await OkAsync(admin, $"/api/v1/materials?{scope}&view=full&q={code}");
        Assert.Equal(1, searched.GetProperty("total").GetInt32());
        Assert.Equal(code, searched.GetProperty("items")[0].GetProperty("code").GetString());
        var summarySearch = await OkAsync(admin, $"/api/v1/materials?{scope}&q={code}");
        Assert.Equal(summarySearch.GetProperty("total").GetInt32(), searched.GetProperty("total").GetInt32());
        await AssertSummaryUnchangedAsync(admin, $"/api/v1/materials?{scope}");
        await AssertBadViewAsync(admin, "/api/v1/materials");

        using var stock = await PersonAsync(factory, admin, Permissions.InventoryView);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        Assert.Equal(HttpStatusCode.OK, (await stock.Client.GetAsync(U($"/api/v1/materials?{scope}&view=full"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/materials?{scope}&view=full"))).StatusCode);

        var two = await StatementsAsync(admin, $"/api/v1/materials?{scope}&view=full&pageSize=2");
        var twenty = await StatementsAsync(admin, $"/api/v1/materials?{scope}&view=full&pageSize=20");
        Assert.Equal(two, twenty);
        Assert.InRange(twenty, 1, StatementBudget);
    }

    // ---- warehouses ---------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Warehouses_full_keep_the_hierarchy_order_and_equal_the_single_warehouse()
    {
        using var admin = await factory.AdminClientAsync();
        var (main, _, _) = await WarehouseAsync(admin, shelves: 3);
        await WarehouseAsync(admin, shelves: 1, parentId: main);
        await WarehouseAsync(admin, shelves: 0, parentId: main);
        await WarehouseAsync(admin, shelves: 2);

        var summary = await OkAsync(admin, "/api/v1/warehouses");
        var full = await OkAsync(admin, "/api/v1/warehouses?view=full");

        Assert.Equal(Ids(summary), Ids(full)); // depth first, siblings by code
        Assert.True(summary[0].TryGetProperty("depth", out _) && !summary[0].TryGetProperty("shelves", out _));
        Assert.True(full[0].TryGetProperty("shelves", out _) && full[0].TryGetProperty("version", out _));
        await AssertEqualToSingleAsync(admin, full.EnumerateArray(), "/api/v1/warehouses");
        await AssertSummaryUnchangedAsync(admin, "/api/v1/warehouses");
        await AssertBadViewAsync(admin, "/api/v1/warehouses");

        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U("/api/v1/warehouses?view=full"))).StatusCode);

        var before = await StatementsAsync(admin, "/api/v1/warehouses?view=full");
        for (var i = 0; i < 6; i++)
        {
            await WarehouseAsync(admin, shelves: 1);
        }

        var after = await StatementsAsync(admin, "/api/v1/warehouses?view=full");
        Assert.Equal(before, after);
        Assert.InRange(after, 1, StatementBudget);
    }

    // ---- requisitions -------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Requisitions_full_items_equal_the_single_requisition_and_keep_counts_and_paging()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var card = await CardAsync(admin, "raw", warehouse, shelves[0], 500);
        var other = await CardAsync(admin, "consumable", warehouse, shelves[1], 40);
        var cancelled = Guid.Empty;
        for (var i = 0; i < 22; i++)
        {
            var (id, etag, _) = await CreatedAsync(await RequisitionAsync(admin, warehouseId: warehouse, lines: i % 3 == 0 ? new[] { (card, 2m), (other, 1m) } : new[] { (card, 1m + i) }));
            if (i == 4)
            {
                Assert.Equal(HttpStatusCode.OK, (await StatusAsync(admin, id, etag, "cancelled")).StatusCode);
                cancelled = id;
            }
        }

        var scope = $"warehouseId={warehouse}";
        var summary = await OkAsync(admin, $"/api/v1/requisitions?{scope}&pageSize=20");
        var full = await OkAsync(admin, $"/api/v1/requisitions?{scope}&view=full&pageSize=20");

        Assert.Equal(summary.GetProperty("counts").GetRawText(), full.GetProperty("counts").GetRawText());
        var page = full.GetProperty("page");
        Assert.Equal(Ids(summary.GetProperty("page").GetProperty("items")), Ids(page.GetProperty("items")));
        Assert.Equal((1, 20, 22, true), (page.GetProperty("page").GetInt32(), page.GetProperty("pageSize").GetInt32(), page.GetProperty("total").GetInt32(), page.GetProperty("hasNextPage").GetBoolean()));
        Assert.True(page.GetProperty("items")[0].TryGetProperty("lines", out _));
        await AssertEqualToSingleAsync(admin, page.GetProperty("items").EnumerateArray(), "/api/v1/requisitions");

        var page2 = await OkAsync(admin, $"/api/v1/requisitions?{scope}&view=full&pageSize=20&page=2");
        Assert.Equal(2, page2.GetProperty("page").GetProperty("items").GetArrayLength());
        var open = await OkAsync(admin, $"/api/v1/requisitions?{scope}&view=full&status=open&pageSize=50");
        Assert.Equal(21, open.GetProperty("page").GetProperty("total").GetInt32()); // the cancelled one is not open
        Assert.DoesNotContain(cancelled, Ids(open.GetProperty("page").GetProperty("items")));
        await AssertSummaryUnchangedAsync(admin, $"/api/v1/requisitions?{scope}");
        await AssertBadViewAsync(admin, "/api/v1/requisitions");

        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/requisitions?{scope}&view=full"))).StatusCode);

        var two = await StatementsAsync(admin, $"/api/v1/requisitions?{scope}&view=full&pageSize=2");
        var twenty = await StatementsAsync(admin, $"/api/v1/requisitions?{scope}&view=full&pageSize=20");
        Assert.Equal(two, twenty);
        Assert.InRange(twenty, 1, StatementBudget);
    }

    // ---- purchases ----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Purchases_full_items_equal_the_single_request_with_stages_contacts_quotes_and_mcdm()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var prefix = Unique("FULLP");
        for (var i = 0; i < 22; i++)
        {
            var flow = await PurchaseAsync(admin, quantity: 5 + i, title: $"{prefix}-{i:00}");
            if (i < 3)
            {
                await WalkAsync(flow, supplier, null, i == 0 ? "rfq-sent" : i == 1 ? "mcdm-decision" : "po-created");
            }
        }

        var scope = $"q={prefix}";
        var summary = await OkAsync(admin, $"/api/v1/purchases?{scope}&pageSize=20");
        var full = await OkAsync(admin, $"/api/v1/purchases?{scope}&view=full&pageSize=20");

        Assert.Equal(Ids(summary.GetProperty("items")), Ids(full.GetProperty("items")));
        Assert.Equal((1, 20, 22, true), (full.GetProperty("page").GetInt32(), full.GetProperty("pageSize").GetInt32(), full.GetProperty("total").GetInt32(), full.GetProperty("hasNextPage").GetBoolean()));
        var first = full.GetProperty("items")[0];
        Assert.True(first.TryGetProperty("stages", out _) && first.TryGetProperty("contacts", out _) && first.TryGetProperty("quotes", out _) && first.TryGetProperty("mcdm", out _));
        await AssertEqualToSingleAsync(admin, full.GetProperty("items").EnumerateArray(), "/api/v1/purchases");

        // The walked ones carry real contacts, quotes and a chosen supplier, and still equal the single record (the oldest three, newest first).
        var page2 = await OkAsync(admin, $"/api/v1/purchases?{scope}&view=full&pageSize=20&page=2");
        Assert.Equal(2, page2.GetProperty("items").GetArrayLength());
        var walked = await OkAsync(admin, $"/api/v1/purchases?{scope}&view=full&pageSize=50");
        var withQuotes = walked.GetProperty("items").EnumerateArray().Where(p => p.GetProperty("quotes").GetArrayLength() > 0).ToList();
        Assert.Equal(2, withQuotes.Count);
        Assert.Contains(walked.GetProperty("items").EnumerateArray(), p => p.GetProperty("contacts").GetArrayLength() > 0);
        Assert.All(withQuotes, p => Assert.False(string.IsNullOrEmpty(p.GetProperty("quotes")[0].GetProperty("supplierName").GetString())));
        await AssertEqualToSingleAsync(admin, walked.GetProperty("items").EnumerateArray(), "/api/v1/purchases");

        var filtered = await OkAsync(admin, $"/api/v1/purchases?{scope}&view=full&state=incoming&pageSize=50");
        var filteredSummary = await OkAsync(admin, $"/api/v1/purchases?{scope}&state=incoming&pageSize=50");
        Assert.Equal(Ids(filteredSummary.GetProperty("items")), Ids(filtered.GetProperty("items")));
        Assert.Equal(1, filtered.GetProperty("total").GetInt32());
        await AssertSummaryUnchangedAsync(admin, $"/api/v1/purchases?{scope}");
        await AssertBadViewAsync(admin, "/api/v1/purchases");

        using var buyer = await PersonAsync(factory, admin, Permissions.ProcurementView);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        Assert.Equal(HttpStatusCode.OK, (await buyer.Client.GetAsync(U($"/api/v1/purchases?{scope}&view=full"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/purchases?{scope}&view=full"))).StatusCode);

        var two = await StatementsAsync(admin, $"/api/v1/purchases?{scope}&view=full&pageSize=2");
        var twenty = await StatementsAsync(admin, $"/api/v1/purchases?{scope}&view=full&pageSize=20");
        Assert.Equal(two, twenty);
        Assert.InRange(twenty, 1, StatementBudget);
    }

    // ---- tasks --------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Tasks_full_items_equal_the_single_task_for_the_manager_and_keep_counts_and_paging()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var tasks = new List<Erp101.IntegrationTests.Tasks.TaskFlow>();
        for (var i = 0; i < 22; i++)
        {
            tasks.Add(await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId)));
        }

        // History, progress and unread chat make the records worth comparing.
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await tasks[i].AcceptAsync(worker.Client)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await tasks[i].StartAsync(worker.Client)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Created, (await tasks[0].PostMessageAsync(worker.Client, "بدأنا")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await tasks[1].PostMessageAsync(admin, "تابع")).StatusCode);

        var scope = $"assigneeId={worker.Id}";
        var summary = await OkAsync(admin, $"/api/v1/tasks?{scope}&pageSize=20");
        var full = await OkAsync(admin, $"/api/v1/tasks?{scope}&view=full&pageSize=20");

        Assert.Equal(summary.GetProperty("counts").GetRawText(), full.GetProperty("counts").GetRawText());
        var page = full.GetProperty("page");
        Assert.Equal(Ids(summary.GetProperty("page").GetProperty("items")), Ids(page.GetProperty("items")));
        Assert.Equal((1, 20, 22, true), (page.GetProperty("page").GetInt32(), page.GetProperty("pageSize").GetInt32(), page.GetProperty("total").GetInt32(), page.GetProperty("hasNextPage").GetBoolean()));
        Assert.True(page.GetProperty("items")[0].TryGetProperty("history", out _) && page.GetProperty("items")[0].TryGetProperty("progressEntries", out _));
        await AssertEqualToSingleAsync(admin, page.GetProperty("items").EnumerateArray(), "/api/v1/tasks");

        var page2 = await OkAsync(admin, $"/api/v1/tasks?{scope}&view=full&pageSize=20&page=2");
        Assert.Equal(2, page2.GetProperty("page").GetProperty("items").GetArrayLength());
        var active = await OkAsync(admin, $"/api/v1/tasks?{scope}&view=full&status=active&pageSize=50");
        Assert.Equal(4, active.GetProperty("page").GetProperty("total").GetInt32());
        await AssertEqualToSingleAsync(admin, active.GetProperty("page").GetProperty("items").EnumerateArray(), "/api/v1/tasks");
        await AssertSummaryUnchangedAsync(admin, $"/api/v1/tasks?{scope}");
        await AssertBadViewAsync(admin, "/api/v1/tasks");

        // Only managers list every task.
        Assert.Equal(HttpStatusCode.Forbidden, (await worker.Client.GetAsync(U($"/api/v1/tasks?{scope}&view=full"))).StatusCode);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/tasks?{scope}&view=full"))).StatusCode);

        var two = await StatementsAsync(admin, $"/api/v1/tasks?{scope}&view=full&pageSize=2");
        var twenty = await StatementsAsync(admin, $"/api/v1/tasks?{scope}&view=full&pageSize=20");
        Assert.Equal(two, twenty);
        Assert.InRange(twenty, 1, StatementBudget);
    }

    [Fact]
    public async Task My_tasks_full_are_only_the_callers_own_and_equal_the_single_task_as_the_caller_sees_it()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var colleague = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var managerOnly = await PersonAsync(factory, admin, Permissions.TasksManage);
        var mine = new List<Erp101.IntegrationTests.Tasks.TaskFlow>();
        for (var i = 0; i < 12; i++)
        {
            mine.Add(await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId)));
        }

        var theirs = await CreateAsync(admin, CustomBody(colleague.Id, colleague.DepartmentId));
        Assert.Equal(HttpStatusCode.OK, (await mine[0].AcceptAsync(worker.Client)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await mine[2].PostMessageAsync(admin, "مرحبا")).StatusCode);

        var summary = await OkAsync(worker.Client, "/api/v1/tasks/mine");
        var full = await OkAsync(worker.Client, "/api/v1/tasks/mine?view=full");

        Assert.Equal(12, full.GetArrayLength());
        Assert.Equal(Ids(summary), Ids(full));
        Assert.DoesNotContain(theirs.Id, Ids(full));
        Assert.True(full[0].TryGetProperty("history", out _) && full[0].TryGetProperty("version", out _));
        Assert.Contains(full.EnumerateArray(), t => t.GetProperty("unread").GetInt32() == 1); // the caller's own unread count
        await AssertEqualToSingleAsync(worker.Client, full.EnumerateArray(), "/api/v1/tasks");
        await AssertSummaryUnchangedAsync(worker.Client, "/api/v1/tasks/mine");
        await AssertBadViewAsync(worker.Client, "/api/v1/tasks/mine");

        // Another caller gets their own tasks, not the first one's, and a manager-only person may not ask at all.
        var colleagueTasks = await OkAsync(colleague.Client, "/api/v1/tasks/mine?view=full");
        Assert.Equal(theirs.Id, Assert.Single(colleagueTasks.EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.Forbidden, (await managerOnly.Client.GetAsync(U("/api/v1/tasks/mine?view=full"))).StatusCode);

        var before = await StatementsAsync(worker.Client, "/api/v1/tasks/mine?view=full");
        for (var i = 0; i < 8; i++)
        {
            await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        }

        var after = await StatementsAsync(worker.Client, "/api/v1/tasks/mine?view=full");
        Assert.Equal(20, (await OkAsync(worker.Client, "/api/v1/tasks/mine?view=full")).GetArrayLength());
        Assert.Equal(before, after);
        Assert.InRange(after, 1, StatementBudget);
    }

    // ---- helpers ------------------------------------------------------------------------------------------------------------------------

    private static async Task<JsonElement> OkAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(U(path));
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }

    private static List<Guid> Ids(JsonElement items) => [.. items.EnumerateArray().Select(i => i.GetProperty("id").GetGuid())];

    /// <summary>Each full item is, character for character, what <c>GET {basePath}/{id}</c> answers.</summary>
    private static async Task AssertEqualToSingleAsync(HttpClient client, IEnumerable<JsonElement> items, string basePath)
    {
        var compared = 0;
        foreach (var item in items)
        {
            var id = item.GetProperty("id").GetGuid();
            var single = await OkAsync(client, $"{basePath}/{id}");
            Assert.Equal(single.GetRawText(), item.GetRawText());
            compared++;
        }

        Assert.True(compared > 0, $"{basePath}: nothing was compared");
    }

    /// <summary><c>view=summary</c> is the default view, byte for byte.</summary>
    private static async Task AssertSummaryUnchangedAsync(HttpClient client, string path)
    {
        var separator = path.Contains('?') ? '&' : '?';
        var plain = await (await client.GetAsync(U(path))).Content.ReadAsStringAsync();
        var explicitSummary = await (await client.GetAsync(U($"{path}{separator}view=summary"))).Content.ReadAsStringAsync();
        Assert.Equal(plain, explicitSummary);
    }

    private static async Task AssertBadViewAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(U($"{path}?view=everything"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Request.InvalidView", await response.ProblemCodeAsync());
    }

    private async Task<int> StatementsAsync(HttpClient client, string path) =>
        await factory.Queries.MeasureAsync(async () =>
        {
            var response = await client.GetAsync(U(path));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await response.Content.ReadAsStringAsync();
        });
}
