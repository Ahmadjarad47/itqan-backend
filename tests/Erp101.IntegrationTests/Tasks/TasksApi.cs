using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;

namespace Erp101.IntegrationTests.Tasks;

/// <summary>Helpers over the part 07 endpoints.</summary>
internal static class TasksApi
{
    /// <summary>A signed-in employee of the first department, holding the given permissions.</summary>
    public sealed record Person(Guid Id, HttpClient Client, Guid DepartmentId) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }

    public static async Task<Person> PersonAsync(ApiFactory factory, HttpClient admin, params string[] permissions)
    {
        var (roleId, _) = await CreateRoleAsync(admin, permissions);
        var (id, email, _) = await CreateEmployeeAsync(admin, roleId);
        return new Person(id, await factory.SignedInClientAsync(email, "First12345"), await AnyDepartmentIdAsync(admin));
    }

    public static async Task<Guid> OtherDepartmentAsync(HttpClient admin)
    {
        var list = await (await admin.GetAsync(U("/api/v1/departments"))).JsonAsync();
        return list[1].GetProperty("id").GetGuid();
    }

    public static object CustomBody(Guid assignee, Guid department, string? title = null, int startOffset = 0, int endOffset = 3, string notes = "") => new
    {
        kind = "custom",
        title = title ?? Unique("مهمة"),
        description = "وصف المهمة",
        departmentId = department,
        assigneeId = assignee,
        startDate = Day(startOffset),
        endDate = Day(endOffset),
        notes,
    };

    public static object OperationBody(Guid operationId, Guid assignee, Guid department, decimal? target = null) => new
    {
        kind = "operation",
        operationId,
        departmentId = department,
        assigneeId = assignee,
        startDate = Day(0),
        endDate = Day(5),
        targetQuantity = target,
    };

    public static object PurchaseBody(Guid nodeId, string stage, Guid assignee, Guid department) => new
    {
        kind = "purchase",
        nodeId,
        purchaseStage = stage,
        departmentId = department,
        assigneeId = assignee,
        startDate = Day(0),
        endDate = Day(5),
    };

    public static async Task<TaskFlow> CreateAsync(HttpClient manager, object body)
    {
        var response = await manager.PostAsJsonAsync(U("/api/v1/tasks"), body);
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"create → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var json = await response.JsonAsync();
        return new TaskFlow(json.GetProperty("id").GetGuid(), response.Headers.ETag!);
    }

    /// <summary>The operation's current plan with new consumables (everything else as it is).</summary>
    public static object PlanWithConsumables(JsonElement op, params object[] consumables) => new
    {
        sequence = op.GetProperty("sequence").GetInt32(),
        name = op.GetProperty("name").GetString(),
        description = "",
        location = "internal",
        companyHourlyRate = 0,
        subcontractor = "",
        externalUnitCost = 0,
        earliestStart = op.GetProperty("earliestStart").GetString(),
        latestFinish = op.GetProperty("latestFinish").GetString(),
        plannedHours = 8,
        setupMinutes = 15,
        runMinutesPerUnit = 30,
        instructions = "",
        inputs = Array.Empty<object>(),
        consumables,
    };
}
