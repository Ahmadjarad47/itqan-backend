using System.Net;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.AuditLog;

/// <summary>GET system/audit-log: everyone's changes, filtered and paged, for admin.audit only.</summary>
[Collection(ApiCollection.Name)]
public sealed class AuditLogTests(ApiFactory factory)
{
    [Fact]
    public async Task Only_admin_audit_reads_the_log()
    {
        using var admin = await factory.AdminClientAsync();
        using var auditor = await PersonAsync(factory, admin, Permissions.AdminAudit);
        using var other = await PersonAsync(factory, admin, Permissions.AdminUsers, Permissions.AdminRoles, Permissions.AdminFields);

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U("/api/v1/system/audit-log"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await auditor.Client.GetAsync(U("/api/v1/system/audit-log"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.Client.GetAsync(U("/api/v1/system/audit-log"))).StatusCode);
    }

    [Fact]
    public async Task A_record_s_insert_and_update_are_listed_newest_first_with_who_made_them()
    {
        using var admin = await factory.AdminClientAsync();
        using var buyer = await PersonAsync(factory, admin, Permissions.ProcurementView, Permissions.SuppliersManage);
        var (supplier, etag, body) = await SupplierAsync(buyer.Client);
        var renamed = body.GetProperty("name").GetString() + " معدل";
        var update = await SendAsync(buyer.Client, HttpMethod.Put, $"/api/v1/suppliers/{supplier}", etag, new
        {
            name = renamed,
            category = "معادن وصاج",
            rating = 5,
            contactPerson = "جهة اتصال",
            phone = "+963 11 555 0000",
            email = "sales@supplier.example",
            city = "دمشق",
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var log = await (await admin.GetAsync(U($"/api/v1/system/audit-log?entityId={supplier}"))).JsonAsync();
        var items = log.GetProperty("items").EnumerateArray().ToList();

        Assert.Equal(2, log.GetProperty("total").GetInt32());
        Assert.Equal(["update", "insert"], items.Select(i => i.GetProperty("action").GetString()!));
        Assert.All(items, i => Assert.Equal("procurement.suppliers", i.GetProperty("entity").GetString()));
        Assert.All(items, i => Assert.Equal(buyer.Id, i.GetProperty("user").GetProperty("id").GetGuid()));
        Assert.All(items, i => Assert.False(string.IsNullOrEmpty(i.GetProperty("user").GetProperty("name").GetString())));
        Assert.Equal(JsonValueKind.Null, items[1].GetProperty("before").ValueKind);
        Assert.Equal(renamed, items[0].GetProperty("after").GetProperty("name").GetString());
        Assert.Equal(body.GetProperty("name").GetString(), items[0].GetProperty("before").GetProperty("name").GetString());
        Assert.False(items[0].GetProperty("after").TryGetProperty("city", out _)); // an update keeps only what changed

        var updates = await (await admin.GetAsync(U($"/api/v1/system/audit-log?entityId={supplier}&action=update"))).JsonAsync();
        Assert.Equal(1, updates.GetProperty("total").GetInt32());

        var byUser = await (await admin.GetAsync(U($"/api/v1/system/audit-log?userId={buyer.Id}&entity=procurement.suppliers"))).JsonAsync();
        Assert.Equal(2, byUser.GetProperty("total").GetInt32());

        // Each row is named as the record was named then; an update that did not touch the name takes it from an earlier row.
        Assert.Equal(renamed, items[0].GetProperty("recordName").GetString());
        Assert.Equal(body.GetProperty("name").GetString(), items[1].GetProperty("recordName").GetString());
        var rated = await SendAsync(buyer.Client, HttpMethod.Put, $"/api/v1/suppliers/{supplier}", update.Headers.ETag!, new
        {
            name = renamed,
            category = "معادن وصاج",
            rating = 3,
            contactPerson = "جهة اتصال",
            phone = "+963 11 555 0000",
            email = "sales@supplier.example",
            city = "دمشق",
        });
        Assert.Equal(HttpStatusCode.OK, rated.StatusCode);
        var newest = (await (await admin.GetAsync(U($"/api/v1/system/audit-log?entityId={supplier}&pageSize=1"))).JsonAsync()).GetProperty("items")[0];
        Assert.False(newest.GetProperty("after").TryGetProperty("name", out _));
        Assert.Equal(renamed, newest.GetProperty("recordName").GetString());
    }

    [Fact]
    public async Task Pages_dates_and_bad_filters()
    {
        using var admin = await factory.AdminClientAsync();
        for (var i = 0; i < 3; i++)
        {
            await SupplierAsync(admin);
        }

        var first = await (await admin.GetAsync(U("/api/v1/system/audit-log?entity=procurement.suppliers&pageSize=2"))).JsonAsync();
        var second = await (await admin.GetAsync(U("/api/v1/system/audit-log?entity=procurement.suppliers&pageSize=2&page=2"))).JsonAsync();
        Assert.Equal(2, first.GetProperty("items").GetArrayLength());
        Assert.Equal(2, first.GetProperty("pageSize").GetInt32());
        Assert.True(first.GetProperty("total").GetInt32() >= 3);
        Assert.Equal(2, second.GetProperty("page").GetInt32());
        var firstAt = first.GetProperty("items")[1].GetProperty("at").GetDateTimeOffset();
        var secondAt = second.GetProperty("items")[0].GetProperty("at").GetDateTimeOffset();
        Assert.True(firstAt >= secondAt);

        var future = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(1).ToString("O"));
        var none = await (await admin.GetAsync(U($"/api/v1/system/audit-log?from={future}"))).JsonAsync();
        Assert.Equal(0, none.GetProperty("total").GetInt32());

        var now = DateTimeOffset.UtcNow;
        var backwards = await admin.GetAsync(U($"/api/v1/system/audit-log?from={Uri.EscapeDataString(now.ToString("O"))}&to={Uri.EscapeDataString(now.AddDays(-1).ToString("O"))}"));
        Assert.Equal(HttpStatusCode.BadRequest, backwards.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/system/audit-log?action=rename"))).StatusCode);
    }
}
