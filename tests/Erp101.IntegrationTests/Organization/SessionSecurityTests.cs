using System.Net;
using System.Net.Http.Json;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Persistence.Seeding;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Organization;

/// <summary>Security: password guessing and the life of a session.</summary>
[Collection(ApiCollection.Name)]
public sealed class SessionSecurityTests(ApiFactory factory)
{
    private const string Right = "Right12345";

    [Fact]
    public async Task Guesses_sent_together_all_count()
    {
        var email = await NewEmployeeAsync();
        using var client = factory.CreateClient();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i => LoginAsync(client, email, $"Wrong1234{i}")));

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, Right)).StatusCode);
    }

    [Fact]
    public async Task An_email_with_unusual_characters_is_limited_too()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, Right, $"o'neil.{Guid.NewGuid():N}@factory.example");
        using var client = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            await LoginAsync(client, email, "Wrong12345");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, Right)).StatusCode);
    }

    [Fact]
    public async Task A_failed_sign_in_changes_nothing_on_the_employee()
    {
        var email = await NewEmployeeAsync();
        var before = await AuditCountAsync();
        using var client = factory.CreateClient();

        await LoginAsync(client, email, "Wrong12345");

        Assert.Equal(before, await AuditCountAsync());
    }

    [Fact]
    public async Task Guessing_the_current_password_is_limited()
    {
        var email = await NewEmployeeAsync();
        using var client = await factory.SignedInClientAsync(email, Right);
        var statuses = new List<HttpStatusCode>();

        for (var i = 0; i < 6; i++)
        {
            statuses.Add((await client.PostAsJsonAsync(U("/api/v1/me/password"), new { currentPassword = "Wrong12345", newPassword = "Mine123456" })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
    }

    [Fact]
    public async Task An_administrator_cannot_reset_their_own_password()
    {
        using var admin = await factory.AdminClientAsync();
        var me = (await (await admin.GetAsync(U("/api/v1/me"))).JsonAsync()).GetProperty("id").GetGuid();

        var response = await admin.PostAsJsonAsync(U($"/api/v1/employees/{me}/reset-password"), new { newPassword = "Other12345" });

        Assert.Equal("Employee.CannotResetOwnPassword", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task One_refresh_token_sent_many_times_at_once_works_at_most_once_and_ends_the_session()
    {
        var email = await NewEmployeeAsync();
        using var client = factory.CreateClient();
        var token = RefreshTokenFrom(await LoginAsync(client, email, Right));

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => RefreshAsync(client, token)));

        var winners = responses.Where(r => r.StatusCode == HttpStatusCode.OK).ToList();
        Assert.True(winners.Count <= 1, $"{winners.Count} requests redeemed one token");
        foreach (var winner in winners)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, RefreshTokenFrom(winner))).StatusCode);
        }
    }

    [Fact]
    public async Task Reusing_a_rotated_token_ends_the_access_token_at_once()
    {
        var email = await NewEmployeeAsync();
        using var client = factory.CreateClient();
        var first = RefreshTokenFrom(await LoginAsync(client, email, Right));
        var session = await (await RefreshAsync(client, first)).Content.ReadFromJsonAsync<SessionDto>();
        client.WithBearer(session!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(U("/api/v1/me"))).StatusCode);

        await RefreshAsync(client, first);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(U("/api/v1/me"))).StatusCode);
    }

    [Fact]
    public async Task Signing_out_with_an_old_token_ends_its_successor()
    {
        var email = await NewEmployeeAsync();
        using var client = factory.CreateClient();
        var login = await LoginAsync(client, email, Right);
        var first = RefreshTokenFrom(login);
        var refreshed = await RefreshAsync(client, first);
        var second = RefreshTokenFrom(refreshed);
        client.WithBearer((await refreshed.Content.ReadFromJsonAsync<SessionDto>())!.AccessToken);

        using var logout = new HttpRequestMessage(HttpMethod.Post, U("/api/v1/auth/logout"));
        logout.Headers.Add("Cookie", $"erp101_refresh={first}");
        await client.SendAsync(logout);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, second)).StatusCode);
    }

    [Fact]
    public async Task A_token_from_before_a_deactivation_stays_dead_after_activation()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, Right);
        using var client = factory.CreateClient();
        var token = RefreshTokenFrom(await LoginAsync(client, email, Right));

        foreach (var action in new[] { "deactivate", "activate" })
        {
            var tag = await ETagOfAsync(admin, $"/api/v1/employees/{id}");
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Post, $"/api/v1/employees/{id}/{action}", tag)).StatusCode);
            if (action == "deactivate")
            {
                // As if the revocation after the commit had been lost.
                await ExecuteAsync("UPDATE people.refresh_tokens SET revoked_at = NULL WHERE employee_id = {0}", id);
            }
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, token)).StatusCode);
    }

    private async Task<string> NewEmployeeAsync()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, Right);
        return email;
    }

    private async Task<int> AuditCountAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM public.audit_log WHERE entity = 'people.employees'").SingleAsync();
    }

    private async Task ExecuteAsync(string sql, params object[] parameters)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.ExecuteSqlRawAsync(sql, parameters);
    }
}
