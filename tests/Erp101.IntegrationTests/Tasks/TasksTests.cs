using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Auditing;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Inventory.WarehouseLinksApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Tasks;

/// <summary>Spec 07 §7: tasks, their flow, progress, the operation link and the chat (T1–T11).</summary>
[Collection(ApiCollection.Name)]
public sealed class TasksTests(ApiFactory factory)
{
    [Fact]
    public async Task S0_the_demo_tasks_are_seeded()
    {
        using var admin = await factory.AdminClientAsync();

        var all = await (await admin.GetAsync(U("/api/v1/tasks?pageSize=200"))).JsonAsync();
        var archived = await (await admin.GetAsync(U("/api/v1/tasks?archived=true"))).JsonAsync();
        var items = all.GetProperty("page").GetProperty("items").EnumerateArray().ToList();

        Assert.True(all.GetProperty("counts").GetProperty("all").GetInt32() >= 10);
        Assert.Contains(items, t => t.GetProperty("kind").GetString() == "operation");
        Assert.Contains(items, t => t.GetProperty("kind").GetString() == "purchase");
        Assert.Contains(items, t => t.GetProperty("kind").GetString() == "custom" && t.GetProperty("projectId").ValueKind == JsonValueKind.Null);
        Assert.Contains(items, t => t.GetProperty("status").GetString() == "rejected");
        Assert.Contains(items, t => t.GetProperty("unread").GetInt32() > 0); // the demo chats, written by others than the admin
        Assert.True(archived.GetProperty("page").GetProperty("total").GetInt32() >= 1);
    }

    [Fact]
    public async Task S1_each_permission_does_its_own_part_and_only_the_assignee_acts()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var colleague = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var manager = await PersonAsync(factory, admin, Permissions.TasksManage);
        using var both = await PersonAsync(factory, admin, Permissions.TasksOwn, Permissions.TasksManage);
        var flow = await CreateAsync(manager.Client, CustomBody(worker.Id, worker.DepartmentId));

        Assert.Equal(HttpStatusCode.Forbidden, (await worker.Client.GetAsync(U("/api/v1/tasks"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await worker.Client.PostAsJsonAsync(U("/api/v1/tasks"), CustomBody(worker.Id, worker.DepartmentId))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.Client.GetAsync(U("/api/v1/tasks"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.Client.GetAsync(U("/api/v1/tasks/mine"))).StatusCode);

        // The assignee and managers read the task; another employee does not.
        Assert.Equal(HttpStatusCode.OK, (await worker.Client.GetAsync(U($"/api/v1/tasks/{flow.Id}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.Client.GetAsync(U($"/api/v1/tasks/{flow.Id}"))).StatusCode);
        var stranger = await colleague.Client.GetAsync(U($"/api/v1/tasks/{flow.Id}"));
        Assert.Equal(HttpStatusCode.Forbidden, stranger.StatusCode);
        Assert.Equal("Task.NotAssignee", await stranger.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await colleague.Client.GetAsync(U($"/api/v1/tasks/{flow.Id}/messages"))).StatusCode);

        // Acting needs tasks.own and being the assignee: a manager alone is refused by the permission, and a holder of both by the assignment.
        Assert.Equal(HttpStatusCode.Forbidden, (await flow.AcceptAsync(manager.Client)).StatusCode);
        var notYours = await flow.AcceptAsync(both.Client);
        Assert.Equal(HttpStatusCode.Forbidden, notYours.StatusCode);
        Assert.Equal("Task.NotAssignee", await notYours.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await flow.AcceptAsync(worker.Client)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await flow.SendAsync(worker.Client, HttpMethod.Delete, string.Empty)).StatusCode);
    }

    [Fact]
    public async Task S2_creating_each_kind_and_its_errors_T1_T3()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var otherDepartment = await OtherDepartmentAsync(admin);

        var custom = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId, "جرد الأدوات"));
        var json = await custom.GetAsync(admin);
        Assert.Matches(@"^TSK-\d{4}-\d{3}$", json.GetProperty("number").GetString());
        Assert.Equal("sent", json.GetProperty("status").GetString());
        Assert.Equal("جرد الأدوات", json.GetProperty("title").GetString());
        Assert.Equal("مهمة مستقلة — غير تابعة لمشروع", json.GetProperty("context").GetString());
        Assert.Single(json.GetProperty("history").EnumerateArray());

        // An operation task takes its component, project and target (the lot size) from the operation.
        var (projectId, _, nodeId) = await Production.ProductionApi.MakeComponentAsync(admin);
        var (opId, _, op) = await Production.ProductionApi.AddOpAsync(admin, nodeId);
        var operation = await CreateAsync(admin, OperationBody(opId, worker.Id, worker.DepartmentId));
        var operationJson = await operation.GetAsync(admin);
        Assert.Equal(nodeId, operationJson.GetProperty("nodeId").GetGuid());
        Assert.Equal(projectId, operationJson.GetProperty("projectId").GetGuid());
        Assert.Equal(2m, operationJson.GetProperty("targetQuantity").GetDecimal()); // 2 units × quantity 1
        Assert.StartsWith($"{op.GetProperty("sequence").GetInt32()} — ", operationJson.GetProperty("title").GetString());

        // A purchase task points at a stage of the component's request that is not done.
        var (_, buyRoot, _, _) = await CreateProjectAsync(admin);
        var (buyNode, _, buyETag) = await AddAsync(admin, buyRoot);
        var purchaseId = (await (await DecideAsync(admin, buyNode, buyETag, "buy")).JsonAsync()).GetProperty("purchaseId").GetGuid();
        var purchase = await CreateAsync(admin, PurchaseBody(buyNode, "rfq-sent", worker.Id, worker.DepartmentId));
        var purchaseJson = await purchase.GetAsync(admin);
        Assert.Equal(purchaseId, purchaseJson.GetProperty("purchaseId").GetGuid());
        Assert.StartsWith("شراء — ", purchaseJson.GetProperty("title").GetString());
        await (await FlowOfAsync(admin, purchaseId)).StageAsync("technical-info");
        Assert.Equal("Task.PurchaseStageDone", await (await admin.PostAsJsonAsync(U("/api/v1/tasks"), PurchaseBody(buyNode, "technical-info", worker.Id, worker.DepartmentId))).ProblemCodeAsync());
        Assert.Equal("Task.PurchaseNotFound", await (await admin.PostAsJsonAsync(U("/api/v1/tasks"), PurchaseBody(nodeId, "rfq-sent", worker.Id, worker.DepartmentId))).ProblemCodeAsync());

        // Errors
        Assert.Equal("Task.AssigneeNotInDepartment", await (await admin.PostAsJsonAsync(U("/api/v1/tasks"), CustomBody(worker.Id, otherDepartment))).ProblemCodeAsync());
        Assert.Equal("Task.AssigneeNotFound", await (await admin.PostAsJsonAsync(U("/api/v1/tasks"), CustomBody(Guid.NewGuid(), worker.DepartmentId))).ProblemCodeAsync());
        Assert.Equal("Task.OperationNotFound", await (await admin.PostAsJsonAsync(U("/api/v1/tasks"), OperationBody(Guid.NewGuid(), worker.Id, worker.DepartmentId))).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(U("/api/v1/tasks"), CustomBody(worker.Id, worker.DepartmentId, " "))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(U("/api/v1/tasks"), CustomBody(worker.Id, worker.DepartmentId, startOffset: 3, endOffset: 1))).StatusCode);
        var (doneOp, doneETag, _) = await Production.ProductionApi.AddOpAsync(admin, nodeId);
        Assert.Equal(HttpStatusCode.OK, (await Production.ProductionApi.CompleteAsync(admin, doneOp, doneETag)).StatusCode);
        Assert.Equal("Task.OperationCompleted", await (await admin.PostAsJsonAsync(U("/api/v1/tasks"), OperationBody(doneOp, worker.Id, worker.DepartmentId))).ProblemCodeAsync());
    }

    [Fact]
    public async Task S3_the_status_path_return_and_resend_T2_T4_T5_T8()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var colleague = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var flow = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));

        Assert.Equal("Task.InvalidStatus", await (await flow.StartAsync(worker.Client)).ProblemCodeAsync());
        Assert.Equal("Task.InvalidStatus", await (await flow.CompleteAsync(worker.Client)).ProblemCodeAsync());
        Assert.Equal("accepted", (await (await flow.AcceptAsync(worker.Client)).JsonAsync()).GetProperty("status").GetString());
        Assert.Equal("Task.InvalidStatus", await (await flow.AcceptAsync(worker.Client)).ProblemCodeAsync());
        Assert.Equal("Task.InvalidStatus", await (await flow.ReturnAsync(worker.Client, "time")).ProblemCodeAsync());
        Assert.Equal("active", (await (await flow.StartAsync(worker.Client)).JsonAsync()).GetProperty("status").GetString());
        var done = await (await flow.CompleteAsync(worker.Client)).JsonAsync();
        Assert.Equal("completed", done.GetProperty("status").GetString());
        Assert.Equal(100m, done.GetProperty("progress").GetDecimal());
        Assert.Equal(4, done.GetProperty("history").GetArrayLength());
        Assert.Equal(worker.Id, done.GetProperty("history")[3].GetProperty("byId").GetGuid());

        // Returning: a reason, and a note for "other".
        var returned = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        var noNote = await returned.ReturnAsync(worker.Client, "other");
        Assert.Equal(HttpStatusCode.BadRequest, noNote.StatusCode);
        var back = await (await returned.ReturnAsync(worker.Client, "department", "ليست من اختصاصنا")).JsonAsync();
        Assert.Equal("rejected", back.GetProperty("status").GetString());
        Assert.Equal("department", back.GetProperty("rejectReason").GetString());
        Assert.Equal("ليست من اختصاصنا", back.GetProperty("rejectNote").GetString());

        // Sending it again to someone else clears the reason; only a returned task can be sent again.
        var notReturned = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        Assert.Equal("Task.InvalidStatus", await (await notReturned.SendAsync(admin, HttpMethod.Post, "/resend", new { departmentId = worker.DepartmentId, assigneeId = colleague.Id })).ProblemCodeAsync());
        var resent = await returned.OkAsync(admin, HttpMethod.Post, "/resend", new { departmentId = colleague.DepartmentId, assigneeId = colleague.Id, note = "إلى زميل" });
        Assert.Equal("sent", resent.GetProperty("status").GetString());
        Assert.Equal(colleague.Id, resent.GetProperty("assigneeId").GetGuid());
        Assert.Equal(JsonValueKind.Null, resent.GetProperty("rejectReason").ValueKind);
        Assert.False(resent.GetProperty("seenByAssignee").GetBoolean());
        Assert.Equal(3, resent.GetProperty("history").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await returned.AcceptAsync(colleague.Client)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await returned.StartAsync(worker.Client)).StatusCode);

        var mine = await (await colleague.Client.GetAsync(U("/api/v1/tasks/mine"))).JsonAsync();
        Assert.Contains(mine.EnumerateArray(), t => t.GetProperty("id").GetGuid() == returned.Id);
        Assert.DoesNotContain((await (await worker.Client.GetAsync(U("/api/v1/tasks/mine"))).JsonAsync()).EnumerateArray(), t => t.GetProperty("id").GetGuid() == returned.Id);
    }

    [Fact]
    public async Task S4_progress_is_logged_while_active_and_raises_the_operation_T6()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var (_, _, nodeId) = await Production.ProductionApi.MakeComponentAsync(admin);
        var (opId, _, _) = await Production.ProductionApi.AddOpAsync(admin, nodeId);
        var flow = await CreateAsync(admin, OperationBody(opId, worker.Id, worker.DepartmentId, target: 4));

        Assert.Equal("Task.NotActive", await (await flow.ProgressAsync(worker.Client, 1)).ProblemCodeAsync());
        await flow.AcceptAsync(worker.Client);
        await flow.StartAsync(worker.Client);
        Assert.Equal(HttpStatusCode.BadRequest, (await flow.ProgressAsync(worker.Client, -1)).StatusCode);

        var first = await (await flow.ProgressAsync(worker.Client, 1, true, "أول دفعة")).JsonAsync();
        Assert.Equal(25m, first.GetProperty("progress").GetDecimal());
        Assert.Equal(25m, (await Production.ProductionApi.GetOperationAsync(admin, opId)).GetProperty("progressPercent").GetDecimal());

        var second = await (await flow.ProgressAsync(worker.Client, 1, false, "عيب بسيط")).JsonAsync();
        Assert.Equal(2m, second.GetProperty("completedQuantity").GetDecimal());
        Assert.Equal(50m, (await Production.ProductionApi.GetOperationAsync(admin, opId)).GetProperty("progressPercent").GetDecimal());
        Assert.Equal(2, second.GetProperty("progressEntries").GetArrayLength());
        Assert.False(second.GetProperty("progressEntries")[1].GetProperty("qualityOk").GetBoolean());

        // A batch of nothing never lowers it, and a not-ok batch does not reject the operation's quality check.
        await flow.ProgressAsync(worker.Client, 0);
        var operation = await Production.ProductionApi.GetOperationAsync(admin, opId);
        Assert.Equal(50m, operation.GetProperty("progressPercent").GetDecimal());
        Assert.NotEqual("rejected", operation.GetProperty("qcStatus").GetString());
    }

    [Fact]
    public async Task S5_completing_an_operation_task_completes_the_operation_and_takes_its_consumables_T7()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var wire = await CardAsync(admin, "consumable", warehouse, shelves[0], 100);
        var gas = await CardAsync(admin, "consumable", warehouse, shelves[1], 1);

        // Enough stock: lot size 2 × 1.5 = 3 taken, once.
        var (_, _, nodeId) = await Production.ProductionApi.MakeComponentAsync(admin);
        var (opId, etag, op) = await Production.ProductionApi.AddOpAsync(admin, nodeId);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{opId}", etag, PlanWithConsumables(op, new { materialId = wire, quantity = 1.5m }))).StatusCode);
        var flow = await CreateAsync(admin, OperationBody(opId, worker.Id, worker.DepartmentId));
        await flow.AcceptAsync(worker.Client);
        await flow.StartAsync(worker.Client);
        Assert.Equal(HttpStatusCode.OK, (await flow.CompleteAsync(worker.Client)).StatusCode);

        var operation = await Production.ProductionApi.GetOperationAsync(admin, opId);
        Assert.True(operation.GetProperty("completed").GetBoolean());
        Assert.True(operation.GetProperty("consumablesPosted").GetBoolean());
        Assert.Equal(100m, operation.GetProperty("progressPercent").GetDecimal());
        Assert.Equal(97m, (await MaterialBodyAsync(admin, wire)).GetProperty("stock").GetDecimal());

        // A short card refuses both: the task stays active, the operation is not completed, nothing is taken.
        var (_, _, shortNode) = await Production.ProductionApi.MakeComponentAsync(admin);
        var (shortOp, shortETag, shortBody) = await Production.ProductionApi.AddOpAsync(admin, shortNode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Put, $"/api/v1/operations/{shortOp}", shortETag, PlanWithConsumables(shortBody, new { materialId = gas, quantity = 1m }))).StatusCode);
        var shortFlow = await CreateAsync(admin, OperationBody(shortOp, worker.Id, worker.DepartmentId));
        await shortFlow.AcceptAsync(worker.Client);
        await shortFlow.StartAsync(worker.Client);

        var refused = await shortFlow.CompleteAsync(worker.Client);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("Stock.Insufficient", await refused.ProblemCodeAsync());
        Assert.Equal("active", (await shortFlow.GetAsync(admin)).GetProperty("status").GetString());
        Assert.False((await Production.ProductionApi.GetOperationAsync(admin, shortOp)).GetProperty("completed").GetBoolean());
        Assert.Equal(1m, (await MaterialBodyAsync(admin, gas)).GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task S6_chat_has_unread_counts_per_person_and_never_changes_the_version_T9()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var manager = await PersonAsync(factory, admin, Permissions.TasksManage);
        using var colleague = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var flow = await CreateAsync(manager.Client, CustomBody(worker.Id, worker.DepartmentId));
        var before = (await flow.GetAsync(worker.Client)).GetProperty("version").GetUInt32();
        var etagBefore = flow.ETag.ToString();

        Assert.Equal(HttpStatusCode.Created, (await flow.PostMessageAsync(manager.Client, "  هل وصلت المواد؟  ")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await flow.PostMessageAsync(manager.Client, "أبلغني عند الجاهزية")).StatusCode);

        // Unread: the worker has the manager's 2; the author has none of their own.
        Assert.Equal(2, (await flow.GetAsync(worker.Client)).GetProperty("unread").GetInt32());
        Assert.Equal(0, (await flow.GetAsync(manager.Client)).GetProperty("unread").GetInt32());
        var mine = await (await worker.Client.GetAsync(U("/api/v1/tasks/mine"))).JsonAsync();
        Assert.Equal(2, mine.EnumerateArray().Single(t => t.GetProperty("id").GetGuid() == flow.Id).GetProperty("unread").GetInt32());

        // Replying moves the author's own marker (the worker has read what came before); the manager now has 1.
        Assert.Equal(HttpStatusCode.Created, (await flow.PostMessageAsync(worker.Client, "وصلت")).StatusCode);
        Assert.Equal(0, (await flow.GetAsync(worker.Client)).GetProperty("unread").GetInt32());
        Assert.Equal(1, (await flow.GetAsync(manager.Client)).GetProperty("unread").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, (await flow.MarkChatReadAsync(manager.Client)).StatusCode);
        Assert.Equal(0, (await flow.GetAsync(manager.Client)).GetProperty("unread").GetInt32());
        await flow.PostMessageAsync(manager.Client, "تمام");
        Assert.Equal(1, (await flow.GetAsync(worker.Client)).GetProperty("unread").GetInt32());

        // Posting never touches the task's version, so a held ETag stays valid.
        Assert.Equal(before, (await flow.GetAsync(worker.Client)).GetProperty("version").GetUInt32());
        Assert.Equal(etagBefore, flow.ETag.ToString());
        Assert.Equal(HttpStatusCode.OK, (await flow.AcceptAsync(worker.Client)).StatusCode);

        var messages = await flow.MessagesAsync(worker.Client);
        Assert.Equal(
            ["هل وصلت المواد؟", "أبلغني عند الجاهزية", "وصلت", "تمام"], messages.EnumerateArray().Select(m => m.GetProperty("text").GetString()!));
        Assert.Equal(manager.Id, messages[0].GetProperty("authorId").GetGuid());
        Assert.Equal(HttpStatusCode.NoContent, (await flow.MarkChatReadAsync(worker.Client)).StatusCode);
        Assert.Equal(0, (await flow.GetAsync(worker.Client)).GetProperty("unread").GetInt32());

        // Rules
        Assert.Equal(HttpStatusCode.BadRequest, (await flow.PostMessageAsync(worker.Client, "   ")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await flow.PostMessageAsync(worker.Client, new string('x', 2001))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await flow.PostMessageAsync(colleague.Client, "تطفّل")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await flow.MarkChatReadAsync(colleague.Client)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await worker.Client.GetAsync(U($"/api/v1/tasks/{Guid.NewGuid()}/messages"))).StatusCode);
    }

    [Fact]
    public async Task S7_delete_only_while_sent_and_unseen_and_with_the_component_T10_T11()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);

        var fresh = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        var seen = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        Assert.Equal(HttpStatusCode.NoContent, (await worker.Client.PostAsync(U($"/api/v1/tasks/{seen.Id}/seen"), null)).StatusCode);
        var accepted = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        await accepted.AcceptAsync(worker.Client);

        var current = await seen.GetAsync(admin);
        Assert.True(current.GetProperty("seenByAssignee").GetBoolean());
        var conflict = await seen.SendAsync(admin, HttpMethod.Delete, string.Empty);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("Task.Started", await conflict.ProblemCodeAsync());
        await accepted.GetAsync(admin);
        Assert.Equal("Task.Started", await (await accepted.SendAsync(admin, HttpMethod.Delete, string.Empty)).ProblemCodeAsync());
        await fresh.PostMessageAsync(admin, "ستُحذف مع المهمة");
        Assert.Equal(HttpStatusCode.NoContent, (await fresh.SendAsync(admin, HttpMethod.Delete, string.Empty)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/tasks/{fresh.Id}"))).StatusCode);

        // Only the assignee marks it seen.
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsync(U($"/api/v1/tasks/{accepted.Id}/seen"), null)).StatusCode);

        // T11: the component's tasks go with it.
        var (_, _, nodeId) = await Production.ProductionApi.MakeComponentAsync(admin);
        var (opId, _, _) = await Production.ProductionApi.AddOpAsync(admin, nodeId);
        var opTask = await CreateAsync(admin, OperationBody(opId, worker.Id, worker.DepartmentId));
        var nodeETag = await ETagOfAsync(admin, $"/api/v1/nodes/{nodeId}");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{nodeId}", nodeETag)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/tasks/{opTask.Id}"))).StatusCode);
    }

    [Fact]
    public async Task S8_deleting_an_operation_or_a_purchase_request_deletes_its_tasks_T11()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var (_, _, nodeId) = await Production.ProductionApi.MakeComponentAsync(admin);
        var (opId, opETag, _) = await Production.ProductionApi.AddOpAsync(admin, nodeId);
        var opTask = await CreateAsync(admin, OperationBody(opId, worker.Id, worker.DepartmentId));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/operations/{opId}", opETag)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/tasks/{opTask.Id}"))).StatusCode);

        var purchase = await PurchaseAsync(admin);
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (buyNode, _, buyETag) = await AddAsync(admin, root);
        var requestId = (await (await DecideAsync(admin, buyNode, buyETag, "buy")).JsonAsync()).GetProperty("purchaseId").GetGuid();
        var purchaseTask = await CreateAsync(admin, PurchaseBody(buyNode, "market-research", worker.Id, worker.DepartmentId));
        var request = await FlowOfAsync(admin, requestId);

        Assert.Equal(HttpStatusCode.NoContent, (await request.SendAsync(HttpMethod.Delete, string.Empty)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/tasks/{purchaseTask.Id}"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/purchases/{purchase.Id}"))).StatusCode);
    }

    [Fact]
    public async Task S9_the_manager_list_filters_and_counts()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var sent = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        var overdue = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId, startOffset: -10, endOffset: -5));
        var accepted = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        await accepted.AcceptAsync(worker.Client);
        var archived = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        await archived.OkAsync(admin, HttpMethod.Put, "/archived", new { archived = true });

        async Task<JsonElement> ListAsync(string filter) => await (await admin.GetAsync(U($"/api/v1/tasks?assigneeId={worker.Id}&{filter}"))).JsonAsync();
        var all = await ListAsync("pageSize=100");
        var counts = all.GetProperty("counts");

        Assert.Equal(3, counts.GetProperty("all").GetInt32());
        Assert.Equal(2, counts.GetProperty("sent").GetInt32());
        Assert.Equal(1, counts.GetProperty("accepted").GetInt32());
        Assert.Equal(1, counts.GetProperty("overdue").GetInt32());
        Assert.Equal(1, counts.GetProperty("archived").GetInt32());
        Assert.Equal(3, all.GetProperty("page").GetProperty("total").GetInt32());
        Assert.Equal(1, (await ListAsync("status=accepted")).GetProperty("page").GetProperty("total").GetInt32());
        Assert.Equal(1, (await ListAsync("overdue=true")).GetProperty("page").GetProperty("total").GetInt32());
        Assert.Equal(archived.Id, (await ListAsync("archived=true")).GetProperty("page").GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.Equal(0, (await ListAsync("kind=operation")).GetProperty("page").GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/tasks?status=nonsense"))).StatusCode);

        var overdueItem = (await ListAsync("overdue=true")).GetProperty("page").GetProperty("items")[0];
        Assert.Equal(overdue.Id, overdueItem.GetProperty("id").GetGuid());
        Assert.True(overdueItem.GetProperty("overdue").GetBoolean());
        Assert.NotEqual(sent.Id, overdueItem.GetProperty("id").GetGuid());

        await archived.OkAsync(admin, HttpMethod.Put, "/archived", new { archived = false });
        Assert.Equal(4, (await ListAsync("pageSize=100")).GetProperty("counts").GetProperty("all").GetInt32());
    }

    [Fact]
    public async Task S10_stale_versions_are_refused_and_changes_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var flow = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        var stale = flow.ETag;
        Assert.Equal(HttpStatusCode.OK, (await flow.AcceptAsync(worker.Client)).StatusCode);

        Assert.Equal(HttpStatusCode.PreconditionFailed, (await flow.SendAsync(worker.Client, HttpMethod.Post, "/start", stale)).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionRequired, (await flow.SendAsync(worker.Client, HttpMethod.Post, "/start", (System.Net.Http.Headers.EntityTagHeaderValue?)null)).StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == flow.Id && e.Entity == "tasks.tasks" && e.Action == AuditAction.Insert));
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == flow.Id && e.Entity == "tasks.tasks" && e.Action == AuditAction.Update));
    }

    [Fact]
    public async Task S11_a_department_with_tasks_cannot_be_deleted()
    {
        using var admin = await factory.AdminClientAsync();
        var created = await admin.PostAsJsonAsync(U("/api/v1/departments"), new { name = Unique("قسم المهام"), icon = "tool" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var department = await created.JsonAsync();
        var departmentId = department.GetProperty("id").GetGuid();
        var (roleId, _) = await CreateRoleAsync(admin, Permissions.TasksOwn);
        var email = $"t-{Guid.NewGuid():N}@factory.example";
        var employee = await admin.PostAsJsonAsync(U("/api/v1/employees"), new { name = "موظف", title = "فني", email, departmentId, roleId, password = "First12345" });
        Assert.Equal(HttpStatusCode.Created, employee.StatusCode);
        var employeeId = (await employee.JsonAsync()).GetProperty("id").GetGuid();
        await CreateAsync(admin, CustomBody(employeeId, departmentId));

        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/departments/{departmentId}", created.Headers.ETag);
        Assert.Equal(HttpStatusCode.Conflict, deleted.StatusCode);
    }
}
