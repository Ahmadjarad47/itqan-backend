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
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.ProgramsProjects.ProgramsProjectsApi;

namespace Erp101.IntegrationTests.ProgramsProjects;

/// <summary>Spec 02 §7: scenarios 1–12 and rules P1–P11.</summary>
[Collection(ApiCollection.Name)]
public sealed class ProgramsProjectsTests(ApiFactory factory)
{
    [Fact]
    public async Task Demo_seed_has_the_front_end_hierarchy()
    {
        using var admin = await factory.AdminClientAsync();

        var tree = await (await admin.GetAsync(U("/api/v1/hierarchy"))).JsonAsync();
        var programA = tree.GetProperty("programs").EnumerateArray().Single(p => p.GetProperty("code").GetString() == "A");
        var atl = programA.GetProperty("projects").EnumerateArray().Single(p => p.GetProperty("code").GetString() == "ATL-200");
        var model1 = atl.GetProperty("models").EnumerateArray().Single(m => m.GetProperty("code").GetString() == "ATL-200.1");

        Assert.Equal("RAD", tree.GetProperty("company").GetProperty("code").GetString());
        Assert.Equal("active", atl.GetProperty("status").GetString());
        Assert.Equal(2, model1.GetProperty("units").GetProperty("total").GetInt32());
        Assert.Equal(1, model1.GetProperty("units").GetProperty("testing").GetInt32());
        Assert.Equal(1, model1.GetProperty("units").GetProperty("inProduction").GetInt32());
    }

    [Fact]
    public async Task S1_projects_view_reads_everything_but_cannot_write()
    {
        using var admin = await factory.AdminClientAsync();
        var (roleId, _) = await CreateRoleAsync(admin, Permissions.ProjectsView);
        var (_, email, _) = await CreateEmployeeAsync(admin, roleId);
        using var viewer = await factory.SignedInClientAsync(email, "First12345");

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/hierarchy"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/projects"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(U("/api/v1/company"))).StatusCode);

        var write = await viewer.PostAsJsonAsync(U("/api/v1/programs"), new { code = Unique("X"), name = "x", description = "" });
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);

        // Without projects.view at all, reading is refused too.
        using var operatorClient = await factory.SignedInClientAsync("e-1@factory.example", ApiFactory.DemoPassword);
        Assert.Equal(HttpStatusCode.Forbidden, (await operatorClient.GetAsync(U("/api/v1/projects"))).StatusCode);
    }

    [Fact]
    public async Task S2_a_project_created_under_a_program_appears_in_the_hierarchy()
    {
        using var admin = await factory.AdminClientAsync();
        var (programId, _) = await CreateProgramAsync(admin);
        var (projectId, code, _) = await CreateProjectAsync(admin, programId);

        var project = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}"))).JsonAsync();
        var tree = await (await admin.GetAsync(U("/api/v1/hierarchy"))).JsonAsync();
        var program = tree.GetProperty("programs").EnumerateArray().Single(p => p.GetProperty("id").GetGuid() == programId);

        Assert.Equal("planning", project.GetProperty("status").GetString());
        Assert.Contains(program.GetProperty("projects").EnumerateArray(), p => p.GetProperty("code").GetString() == code);
    }

    [Fact]
    public async Task S3_a_project_moves_between_programs_and_out_of_any_P5()
    {
        using var admin = await factory.AdminClientAsync();
        var (first, _) = await CreateProgramAsync(admin);
        var (second, _) = await CreateProgramAsync(admin);
        var (projectId, code, etag) = await CreateProjectAsync(admin, first);

        var moved = await UpdateProjectAsync(admin, projectId, etag, second);
        Assert.Equal(second, (await moved.JsonAsync()).GetProperty("programId").GetGuid());

        var unassigned = await UpdateProjectAsync(admin, projectId, moved.Headers.ETag!, programId: null);
        Assert.Equal(JsonValueKind.Null, (await unassigned.JsonAsync()).GetProperty("programId").ValueKind);

        var tree = await (await admin.GetAsync(U("/api/v1/hierarchy"))).JsonAsync();
        Assert.Contains(tree.GetProperty("unassignedProjects").EnumerateArray(), p => p.GetProperty("code").GetString() == code);
    }

    [Fact]
    public async Task S4_duplicate_codes_are_409_P1_P2_P7()
    {
        using var admin = await factory.AdminClientAsync();

        var program = await admin.PostAsJsonAsync(U("/api/v1/programs"), new { code = "A", name = "x", description = "" });
        var project = await admin.PostAsJsonAsync(U("/api/v1/projects"), new
        {
            code = "ATL-200", name = "x", customer = "x", programId = (Guid?)null, productionQuantity = 1, dueDate = "2027-01-01",
        });
        var (projectId, _, _) = await CreateProjectAsync(admin);
        var model = await admin.PostAsJsonAsync(U($"/api/v1/projects/{projectId}/models"), new { code = "ATL-200.1", name = "x", description = "" });

        Assert.Equal("Program.CodeTaken", await program.ProblemCodeAsync());
        Assert.Equal("Project.CodeTaken", await project.ProblemCodeAsync());
        Assert.Equal("ProjectModel.CodeTaken", await model.ProblemCodeAsync());
    }

    [Fact]
    public async Task S5_a_program_with_projects_cannot_be_deleted_until_they_move_P4()
    {
        using var admin = await factory.AdminClientAsync();
        var (programId, programETag) = await CreateProgramAsync(admin);
        var (projectId, _, projectETag) = await CreateProjectAsync(admin, programId);

        var refused = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/programs/{programId}", programETag);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Program.HasProjects", await refused.ProblemCodeAsync());

        await UpdateProjectAsync(admin, projectId, projectETag, programId: null);
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/programs/{programId}", programETag);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task S6_only_a_project_in_planning_is_deleted_and_its_models_go_with_it_P6()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, etag) = await CreateProjectAsync(admin);
        var (modelId, _, modelETag) = await CreateModelAsync(admin, projectId);
        await AddUnitsAsync(admin, modelId, modelETag, 2);

        var active = await UpdateProjectAsync(admin, projectId, etag, null, status: "active");
        var refused = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/projects/{projectId}", active.Headers.ETag);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("Project.NotDeletable", await refused.ProblemCodeAsync());

        var planning = await UpdateProjectAsync(admin, projectId, active.Headers.ETag!, null, status: "planning");
        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/projects/{projectId}", planning.Headers.ETag);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/models/{modelId}"))).StatusCode);
    }

    [Fact]
    public async Task S7_a_model_without_code_gets_the_suggested_one_P7()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, projectCode, _) = await CreateProjectAsync(admin);

        var (_, first, _) = await CreateModelAsync(admin, projectId);
        var (_, second, _) = await CreateModelAsync(admin, projectId);

        Assert.Equal($"{projectCode}.1", first);
        Assert.Equal($"{projectCode}.2", second);
    }

    [Fact]
    public async Task S8_units_are_numbered_after_the_highest_and_removed_numbers_are_not_reused_P8()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, _) = await CreateProjectAsync(admin);
        var (modelId, code, etag) = await CreateModelAsync(admin, projectId);

        var two = await AddUnitsAsync(admin, modelId, etag, 2);
        var five = await AddUnitsAsync(admin, modelId, two.Headers.ETag!, 3);
        var model = await five.JsonAsync();
        var prefix = code[..code.LastIndexOf('.')]; // spec 13, C15: the project code, then the project-wide number
        Assert.Equal([$"{prefix}_1", $"{prefix}_2", $"{prefix}_3", $"{prefix}_4", $"{prefix}_5"], Serials(model));

        var fourth = model.GetProperty("units").EnumerateArray().Single(u => u.GetProperty("number").GetInt32() == 4).GetProperty("id").GetGuid();
        var removed = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/models/{modelId}/units/{fourth}", five.Headers.ETag);
        var next = await AddUnitsAsync(admin, modelId, removed.Headers.ETag!, 1);

        Assert.Equal([$"{prefix}_1", $"{prefix}_2", $"{prefix}_3", $"{prefix}_5", $"{prefix}_6"], Serials(await next.JsonAsync()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task Units_batch_must_be_between_1_and_50_P8(int count)
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, _) = await CreateProjectAsync(admin);
        var (modelId, _, etag) = await CreateModelAsync(admin, projectId);

        var response = await AddUnitsAsync(admin, modelId, etag, count);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task S9_a_unit_change_with_a_stale_model_etag_is_412()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, _) = await CreateProjectAsync(admin);
        var (modelId, _, etag) = await CreateModelAsync(admin, projectId);
        var added = await AddUnitsAsync(admin, modelId, etag, 1);
        var unitId = (await added.JsonAsync()).GetProperty("units")[0].GetProperty("id").GetGuid();
        var stale = added.Headers.ETag;

        var first = await SendAsync(admin, HttpMethod.Put, $"/api/v1/models/{modelId}/units/{unitId}", stale, new { status = "in-production", note = "" });
        var second = await SendAsync(admin, HttpMethod.Put, $"/api/v1/models/{modelId}/units/{unitId}", stale, new { status = "delivered", note = "" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("in-production", (await first.JsonAsync()).GetProperty("units")[0].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.PreconditionFailed, second.StatusCode);
    }

    [Fact]
    public async Task An_unknown_status_is_400()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, _, etag) = await CreateProjectAsync(admin);

        var response = await UpdateProjectAsync(admin, projectId, etag, null, status: "cancelled");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task S10_production_quantity_below_one_is_400_in_arabic_P3()
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.PostAsJsonAsync(U("/api/v1/projects"), new
        {
            code = Unique("PJ"), name = "x", customer = "x", programId = (Guid?)null, productionQuantity = 0, dueDate = "2027-01-01",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var message = (await response.JsonAsync()).GetProperty("errors").GetProperty("productionQuantity")[0].GetString();
        Assert.Contains("كمية الإنتاج", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task S11_programs_projects_models_and_units_are_audited()
    {
        using var admin = await factory.AdminClientAsync();
        var (programId, _) = await CreateProgramAsync(admin);
        var (projectId, _, _) = await CreateProjectAsync(admin, programId);
        var (modelId, _, etag) = await CreateModelAsync(admin, projectId);
        var units = await (await AddUnitsAsync(admin, modelId, etag, 1)).JsonAsync();
        var unitId = units.GetProperty("units")[0].GetProperty("id").GetGuid();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Guid[] ids = [programId, projectId, modelId, unitId];
        var audited = await db.Set<AuditLogEntry>().Where(e => ids.Contains(e.EntityId)).Select(e => e.Entity).Distinct().ToListAsync();

        Assert.Contains("org.programs", audited);
        Assert.Contains("org.projects", audited);
        Assert.Contains("org.project_models", audited);
        Assert.Contains("org.serial_units", audited);
    }

    [Fact]
    public async Task Company_is_edited_with_its_etag()
    {
        using var admin = await factory.AdminClientAsync();
        var etag = await ETagOfAsync(admin, "/api/v1/company");

        var updated = await SendAsync(admin, HttpMethod.Put, "/api/v1/company", etag, new { code = "RAD", name = $"الشركة {Guid.NewGuid():N}"[..20] });
        var stale = await SendAsync(admin, HttpMethod.Put, "/api/v1/company", etag, new { code = "RAD", name = "الشركة" });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
    }

    [Fact]
    public async Task Projects_list_filters_by_status_and_search()
    {
        using var admin = await factory.AdminClientAsync();

        var planning = await (await admin.GetAsync(U("/api/v1/projects?status=planning&q=CV-12"))).JsonAsync();

        var item = Assert.Single(planning.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal("CV-12", item.GetProperty("code").GetString());
        Assert.Equal("A", item.GetProperty("programCode").GetString());
        Assert.Equal(2, item.GetProperty("modelCount").GetInt32());
    }

    [Fact]
    public async Task Status_filter_reads_kebab_case_and_rejects_unknown_values()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, code, etag) = await CreateProjectAsync(admin);
        await UpdateProjectAsync(admin, projectId, etag, null, status: "on-hold");

        var onHold = await (await admin.GetAsync(U($"/api/v1/projects?status=on-hold&q={code}"))).JsonAsync();
        var unknown = await admin.GetAsync(U("/api/v1/projects?status=cancelled"));

        Assert.Equal("on-hold", Assert.Single(onHold.GetProperty("items").EnumerateArray().ToList()).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("Request.InvalidEnum", await unknown.ProblemCodeAsync());
    }

    [Fact]
    public async Task S12_every_endpoint_is_documented_under_its_group()
    {
        using var anonymous = factory.CreateClient();
        var document = await (await anonymous.GetAsync(U("/openapi/v1.json"))).JsonAsync();
        var paths = document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();

        string[] expected =
        [
            "/api/v1/company", "/api/v1/hierarchy", "/api/v1/programs", "/api/v1/programs/{id}", "/api/v1/projects",
            "/api/v1/projects/{id}", "/api/v1/projects/{projectId}/models", "/api/v1/models/{id}", "/api/v1/models/{id}/units",
            "/api/v1/models/{id}/units/{unitId}",
        ];
        Assert.All(expected, path => Assert.Contains(path, paths));
        Assert.Contains("البرامج والمشاريع", document.GetRawText(), StringComparison.Ordinal);
    }
}
