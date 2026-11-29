using System.Net;
using System.Net.Http.Json;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence.Seeding;
using Erp101.IntegrationTests.Foundation;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Organization;

/// <summary>Spec 01 §8, scenarios 1, 2, 5, 6, 7, 8: signing in and sessions.</summary>
[Collection(ApiCollection.Name)]
public sealed class AuthenticationTests(ApiFactory factory)
{
    [Fact]
    public async Task S1_admin_signs_in_and_me_returns_all_twenty_permissions()
    {
        using var admin = await factory.AdminClientAsync();

        var me = await (await admin.GetAsync(U("/api/v1/me"))).JsonAsync();

        Assert.Equal(ApiFactory.AdminEmail, me.GetProperty("email").GetString());
        Assert.True(me.GetProperty("role").GetProperty("isAdministrator").GetBoolean());
        Assert.Equal(Permissions.All, me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));
    }

    [Theory]
    [InlineData("/api/v1/me")]
    [InlineData("/api/v1/departments")]
    [InlineData("/api/v1/employees")]
    public async Task S2_without_a_token_everything_is_401_problem(string path)
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync(U(path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("يجب تسجيل الدخول", (await Problem.ReadAsync(response)).Title);
    }

    [Fact]
    public async Task S2_health_and_docs_stay_open()
    {
        using var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(U("/health"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(U("/openapi/v1.json"))).StatusCode);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_answer()
    {
        using var client = factory.CreateClient();

        var wrongPassword = await LoginAsync(client, ApiFactory.AdminEmail, "Wrong12345");
        var unknownEmail = await LoginAsync(client, "nobody@factory.example", "Wrong12345");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal("Auth.InvalidCredentials", await wrongPassword.ProblemCodeAsync());
        Assert.Equal("Auth.InvalidCredentials", await unknownEmail.ProblemCodeAsync());
    }

    [Fact]
    public async Task S5_five_wrong_passwords_lock_the_account_even_for_the_right_one()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "Right12345");
        using var client = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            await LoginAsync(client, email, "Wrong12345");
        }

        var sixth = await LoginAsync(client, email, "Right12345");

        Assert.Equal(HttpStatusCode.Unauthorized, sixth.StatusCode);
        // The same answer as a wrong password: being locked out reveals nothing.
        Assert.Equal("Auth.InvalidCredentials", await sixth.ProblemCodeAsync());
    }

    [Fact]
    public async Task S6_refresh_rotates_and_reusing_the_old_token_ends_every_session()
    {
        using var client = factory.CreateClient();
        var login = await LoginAsync(client, "u-pm@factory.example", ApiFactory.DemoPassword);
        var first = RefreshTokenFrom(login);

        var refreshed = await RefreshAsync(client, first);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = RefreshTokenFrom(refreshed);
        Assert.NotEqual(first, second);

        // Someone replays the first token: refused, and the legitimate second token dies too.
        var replay = await RefreshAsync(client, first);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, second)).StatusCode);
    }

    [Fact]
    public async Task S7_admin_chosen_password_must_be_changed_then_the_flag_clears()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        using var client = factory.CreateClient();

        var first = await (await LoginAsync(client, email, "First12345")).Content.ReadFromJsonAsync<SessionDto>();
        Assert.True(first!.MustChangePassword);

        client.WithBearer(first.AccessToken);
        var changed = await client.PostAsJsonAsync(U("/api/v1/me/password"), new { currentPassword = "First12345", newPassword = "Mine12345" });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var session = await changed.Content.ReadFromJsonAsync<SessionDto>();
        Assert.False(session!.MustChangePassword);

        // The old access token belonged to the old password: refused. The new one works.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(U("/api/v1/me"))).StatusCode);
        client.WithBearer(session.AccessToken);
        var me = await (await client.GetAsync(U("/api/v1/me"))).JsonAsync();
        Assert.False(me.GetProperty("mustChangePassword").GetBoolean());

        using var fresh = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(fresh, email, "Mine12345")).StatusCode);
    }

    [Fact]
    public async Task Weak_new_password_is_400_in_arabic()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        using var client = await factory.SignedInClientAsync(email, "First12345");

        var response = await client.PostAsJsonAsync(U("/api/v1/me/password"), new { currentPassword = "First12345", newPassword = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.JsonAsync()).GetProperty("errors").GetProperty("newPassword");
        Assert.Contains(errors.EnumerateArray(), e => e.GetString()!.Contains("8 أحرف", StringComparison.Ordinal));
    }

    [Fact]
    public async Task S8_deactivated_employee_cannot_sign_in_refresh_or_use_an_open_session()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, email, etag) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        using var employee = factory.CreateClient();
        var login = await LoginAsync(employee, email, "First12345");
        var session = await login.Content.ReadFromJsonAsync<SessionDto>();
        var refresh = RefreshTokenFrom(login);
        employee.WithBearer(session!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync(U("/api/v1/me"))).StatusCode);

        var deactivate = await SendAsync(admin, HttpMethod.Post, $"/api/v1/employees/{id}/deactivate", etag);
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await employee.GetAsync(U("/api/v1/me"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(factory.CreateClient(), refresh)).StatusCode);
        Assert.Equal("Auth.InvalidCredentials", await (await LoginAsync(factory.CreateClient(), email, "First12345")).ProblemCodeAsync());
    }

    [Fact]
    public async Task Admin_password_reset_ends_sessions_and_requires_a_change()
    {
        using var admin = await factory.AdminClientAsync();
        var (id, email, _) = await CreateEmployeeAsync(admin, PeopleSeeder.RoleIds.Operator, "First12345");
        using var employee = await factory.SignedInClientAsync(email, "First12345");

        var reset = await admin.PostAsJsonAsync(U($"/api/v1/employees/{id}/reset-password"), new { newPassword = "Reset12345" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await employee.GetAsync(U("/api/v1/me"))).StatusCode);
        var again = await (await LoginAsync(factory.CreateClient(), email, "Reset12345")).Content.ReadFromJsonAsync<SessionDto>();
        Assert.True(again!.MustChangePassword);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        using var client = factory.CreateClient();
        var login = await LoginAsync(client, "u-eng@factory.example", ApiFactory.DemoPassword);
        var refresh = RefreshTokenFrom(login);
        client.WithBearer((await login.Content.ReadFromJsonAsync<SessionDto>())!.AccessToken);

        using var logout = new HttpRequestMessage(HttpMethod.Post, U("/api/v1/auth/logout"));
        logout.Headers.Add("Cookie", $"{RefreshCookie}={refresh}");
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(logout)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(factory.CreateClient(), refresh)).StatusCode);
    }

    [Fact]
    public async Task Sign_in_is_rate_limited_per_client()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:AuthPerMinute", "2"));
        using var client = limited.CreateClient();

        await LoginAsync(client, "nobody@factory.example", "Wrong12345");
        await LoginAsync(client, "nobody@factory.example", "Wrong12345");
        var third = await LoginAsync(client, "nobody@factory.example", "Wrong12345");

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }
}
