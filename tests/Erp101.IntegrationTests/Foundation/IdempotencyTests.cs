using System.Net;
using System.Net.Http.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>The Idempotency-Key header (IdempotencyMiddleware): one request per key, a repeat gets the first answer back.</summary>
[Collection(ApiCollection.Name)]
public sealed class IdempotencyTests(ApiFactory factory)
{
    private static HttpRequestMessage Purchase(string key, string title) => new(HttpMethod.Post, U("/api/v1/purchases"))
    {
        Content = JsonContent.Create(new { title, quantity = 1, unit = "pcs", priority = "normal" }),
        Headers = { { "Idempotency-Key", key } },
    };

    private static async Task<int> CountAsync(HttpClient client, string title) =>
        (await (await client.GetAsync(U($"/api/v1/purchases?q={Uri.EscapeDataString(title)}&pageSize=50"))).JsonAsync()).GetProperty("total").GetInt32();

    [Fact]
    public async Task The_same_request_sent_again_gets_the_first_answer_and_creates_nothing()
    {
        using var admin = await factory.AdminClientAsync();
        var key = Guid.NewGuid().ToString();
        var title = Unique("طلب مفتاح");

        var first = await admin.SendAsync(Purchase(key, title));
        var again = await admin.SendAsync(Purchase(key, title));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
        Assert.True(again.Headers.Contains("Idempotent-Replayed"));
        Assert.Equal((await first.JsonAsync()).GetProperty("id").GetGuid(), (await again.JsonAsync()).GetProperty("id").GetGuid());
        Assert.Equal(first.Headers.ETag, again.Headers.ETag);
        Assert.Equal(1, await CountAsync(admin, title));
    }

    [Fact]
    public async Task Twelve_copies_sent_at_once_create_one_record()
    {
        using var admin = await factory.AdminClientAsync();
        var key = Guid.NewGuid().ToString();
        var title = Unique("طلب نقرات");

        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => admin.SendAsync(Purchase(key, title))));

        // One runs; the rest are told it is still running (409, Retry-After) or get its answer back.
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created && !r.Headers.Contains("Idempotent-Replayed")));
        Assert.All(responses.Where(r => r.StatusCode == HttpStatusCode.Conflict), r => Assert.NotNull(r.Headers.RetryAfter));
        foreach (var conflict in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
        {
            Assert.Equal("Idempotency.InProgress", await conflict.ProblemCodeAsync());
        }

        Assert.Equal(1, await CountAsync(admin, title));
    }

    [Fact]
    public async Task A_key_reused_for_a_different_request_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var key = Guid.NewGuid().ToString();

        Assert.Equal(HttpStatusCode.Created, (await admin.SendAsync(Purchase(key, Unique("أول")))).StatusCode);
        var other = await admin.SendAsync(Purchase(key, Unique("مختلف")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, other.StatusCode);
        Assert.Equal("Idempotency.KeyReused", await other.ProblemCodeAsync());
    }

    [Fact]
    public async Task A_key_belongs_to_one_employee()
    {
        using var admin = await factory.AdminClientAsync();
        var (roleId, _) = await CreateRoleAsync(admin, Erp101.Domain.People.Permissions.ProcurementView, Erp101.Domain.People.Permissions.ProcurementManage);
        var (_, email, _) = await CreateEmployeeAsync(admin, roleId);
        using var buyer = await factory.SignedInClientAsync(email, "First12345");
        var key = Guid.NewGuid().ToString();
        var title = Unique("مفتاح مشترك");

        var mine = await admin.SendAsync(Purchase(key, title));
        var theirs = await buyer.SendAsync(Purchase(key, title));

        Assert.Equal(HttpStatusCode.Created, mine.StatusCode);
        Assert.Equal(HttpStatusCode.Created, theirs.StatusCode);
        Assert.False(theirs.Headers.Contains("Idempotent-Replayed"));
        Assert.Equal(2, await CountAsync(admin, title));
    }

    [Fact]
    public async Task After_a_refusal_the_same_key_runs_again()
    {
        using var admin = await factory.AdminClientAsync();
        var key = Guid.NewGuid().ToString();
        var refused = new HttpRequestMessage(HttpMethod.Post, U("/api/v1/purchases"))
        {
            Content = JsonContent.Create(new { title = "", quantity = 0, unit = "pcs", priority = "normal" }),
            Headers = { { "Idempotency-Key", key } },
        };

        var first = await admin.SendAsync(refused);
        var again = await admin.SendAsync(new HttpRequestMessage(HttpMethod.Post, U("/api/v1/purchases"))
        {
            Content = JsonContent.Create(new { title = "", quantity = 0, unit = "pcs", priority = "normal" }),
            Headers = { { "Idempotency-Key", key } },
        });

        Assert.Equal(HttpStatusCode.BadRequest, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode); // ran again (validation), not "in progress" nor "key reused"
        Assert.False(again.Headers.Contains("Idempotent-Replayed"));
    }

    [Fact]
    public async Task Without_the_header_nothing_changes_and_a_bad_key_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var title = Unique("بلا مفتاح");
        var body = new { title, quantity = 1, unit = "pcs", priority = "normal" };

        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync(U("/api/v1/purchases"), body)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync(U("/api/v1/purchases"), body)).StatusCode);
        Assert.Equal(2, await CountAsync(admin, title));

        var bad = await admin.SendAsync(Purchase(new string('x', 101), Unique("مفتاح طويل")));
        Assert.Equal("Idempotency.InvalidKey", await bad.ProblemCodeAsync());
    }
}
