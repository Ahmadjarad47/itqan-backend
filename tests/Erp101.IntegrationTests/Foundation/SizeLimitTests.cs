using System.Net;
using System.Net.Http.Json;
using System.Text;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>Security: bodies, lists and heavy reads are bounded.</summary>
[Collection(ApiCollection.Name)]
public sealed class SizeLimitTests(ApiFactory factory)
{
    [Fact]
    public async Task An_anonymous_login_cannot_send_a_large_body()
    {
        using var client = factory.CreateClient();
        using var body = new StringContent("{\"email\":\"" + new string('a', 2 * 1024 * 1024) + "\"}", Encoding.UTF8, "application/json");

        var response = await client.PostAsync(U("/api/v1/auth/login"), body);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task An_upload_may_still_be_larger_than_other_bodies()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);

        var response = await UploadAsync(admin, "bom-node", root, "big.zip", Bytes(2 * 1024 * 1024));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task A_requisition_with_too_many_lines_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin);

        var response = await admin.PostAsJsonAsync(U("/api/v1/requisitions"), new
        {
            origin = "system", requester = "r", requestDate = "2026-01-01", dueDate = "2026-01-02", warehouseId = warehouse,
            lines = Enumerable.Range(0, 201).Select(_ => new { materialId = material, quantity = 1 }),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_sixth_warehouse_level_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        Guid? parent = null;
        for (var level = 0; level < 5; level++)
        {
            (var id, _, _) = await WarehouseAsync(admin, shelves: 0, parentId: parent);
            parent = id;
        }

        var response = await admin.PostAsJsonAsync(U("/api/v1/warehouses"), new { code = Unique("WH"), name = "sixth", parentId = parent });

        Assert.Equal("Warehouse.TooDeep", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task Heavy_reports_are_limited_per_employee()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:HeavyPerMinute", "2"));
        using var admin = await factory.AdminClientAsync();
        using var client = limited.CreateClient();
        client.DefaultRequestHeaders.Authorization = admin.DefaultRequestHeaders.Authorization;
        var statuses = new List<HttpStatusCode>();

        for (var i = 0; i < 3; i++)
        {
            statuses.Add((await client.GetAsync(U("/api/v1/inventory/reports/expiring"))).StatusCode);
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }
}
