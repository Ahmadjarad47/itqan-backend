using System.Net;
using System.Net.Http.Json;
using Erp101.Infrastructure.Persistence.Seeding;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.SignalR.Client;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Organization;

/// <summary>Security: a password chosen by someone else opens nothing until it is changed, and the hub follows access changes.</summary>
[Collection(ApiCollection.Name)]
public sealed class ForcedPasswordChangeTests(ApiFactory factory)
{
    [Fact]
    public async Task A_temporary_password_only_allows_changing_it()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        using var client = factory.CreateClient();
        var session = await (await LoginAsync(client, email, "First12345")).Content.ReadFromJsonAsync<SessionDto>();
        client.WithBearer(session!.AccessToken);

        var refused = await client.GetAsync(U("/api/v1/employees"));

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("Auth.PasswordChangeRequired", await refused.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(U("/api/v1/me"))).StatusCode);
        await Assert.ThrowsAnyAsync<Exception>(() => ConnectAsync(session.AccessToken));

        var changed = await client.PostAsJsonAsync(U("/api/v1/me/password"), new { currentPassword = "First12345", newPassword = "Mine123456" });
        client.WithBearer((await changed.Content.ReadFromJsonAsync<SessionDto>())!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(U("/api/v1/employees"))).StatusCode);
    }

    [Fact]
    public async Task Only_user_administrators_see_who_still_has_a_temporary_password()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, _, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        var (_, other, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        using var operatorClient = await factory.SignedInClientAsync(other, "First12345");

        var seenByOperator = await (await operatorClient.GetAsync(U($"/api/v1/employees/{id}"))).JsonAsync();
        var seenByAdmin = await (await admin.GetAsync(U($"/api/v1/employees/{id}"))).JsonAsync();

        Assert.False(seenByOperator.TryGetProperty("mustChangePassword", out var hidden) && hidden.ValueKind != System.Text.Json.JsonValueKind.Null);
        Assert.True(seenByAdmin.GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task Deactivation_closes_the_open_live_connection()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        using var client = await factory.SignedInClientAsync(email, "First12345");
        await using var live = await ConnectAsync(client.DefaultRequestHeaders.Authorization!.Parameter!);
        var closed = new TaskCompletionSource();
        live.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };
        var tag = await ETagOfAsync(admin, $"/api/v1/employees/{id}");

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(admin, HttpMethod.Post, $"/api/v1/employees/{id}/deactivate", tag)).StatusCode);

        await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private async Task<HubConnection> ConnectAsync(string token)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/live"), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
            })
            .Build();
        await connection.StartAsync();
        return connection;
    }
}
