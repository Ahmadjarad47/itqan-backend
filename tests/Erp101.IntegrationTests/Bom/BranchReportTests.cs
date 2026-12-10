using System.Net;
using ClosedXML.Excel;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Bom;

/// <summary>Spec 16: GET nodes/{id}/report downloads the branch workbook.</summary>
[Collection(ApiCollection.Name)]
public sealed class BranchReportTests(ApiFactory factory)
{
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [Fact]
    public async Task R1_the_branch_downloads_as_a_workbook_with_a_sheet_per_direct_child()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (first, firstCode, _) = await AddAsync(admin, rootId);
        var (second, secondCode, secondETag) = await AddAsync(admin, rootId);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(admin, second, secondETag, "buy", 12.5m)).StatusCode);
        var (_, grandChildCode, _) = await AddAsync(admin, first);

        var response = await admin.GetAsync(U($"/api/v1/nodes/{rootId}/report"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Xlsx, response.Content.Headers.ContentType!.MediaType);
        var disposition = response.Content.Headers.ContentDisposition!;
        Assert.Equal("attachment", disposition.DispositionType);
        Assert.StartsWith("تقرير-", disposition.FileNameStar, StringComparison.Ordinal);
        Assert.EndsWith(".xlsx", disposition.FileNameStar, StringComparison.Ordinal);

        using var book = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        Assert.Equal(["الملخص العام", firstCode, secondCode, "المهام", "المشتريات"], book.Worksheets.Select(s => s.Name));
        Assert.All(book.Worksheets, s => Assert.True(s.RightToLeft));
        Assert.Contains(book.Worksheet(firstCode).CellsUsed(), c => c.GetString() == grandChildCode);
        Assert.Contains(book.Worksheet("الملخص العام").CellsUsed(), c => c.GetString().Contains("الكلفة")); // the admin may see costs
    }

    [Fact]
    public async Task R2_a_leaf_gets_one_sheet_for_itself()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (leaf, leafCode, _) = await AddAsync(admin, rootId);

        var response = await admin.GetAsync(U($"/api/v1/nodes/{leaf}/report"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var book = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        Assert.Equal(["الملخص العام", leafCode, "المهام", "المشتريات"], book.Worksheets.Select(s => s.Name));
    }

    [Fact]
    public async Task R3_without_costing_view_no_cost_appears_in_the_workbook()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        await AddAsync(admin, rootId);
        var (role, _) = await CreateRoleAsync(admin, Permissions.ProjectsView);
        var (_, email, _) = await CreateEmployeeAsync(admin, role);
        using var viewer = await factory.SignedInClientAsync(email, "First12345");

        var response = await viewer.GetAsync(U($"/api/v1/nodes/{rootId}/report"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var book = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        Assert.DoesNotContain(book.Worksheets.SelectMany(s => s.CellsUsed()), c => c.GetString().Contains("كلفة") || c.GetString().Contains("الكلفة"));
    }

    [Fact]
    public async Task R4_an_unknown_node_is_404_with_the_bom_node_problem()
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.GetAsync(U($"/api/v1/nodes/{Guid.NewGuid()}/report"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("BomNode.NotFound", await response.ProblemCodeAsync());
    }

    [Fact]
    public async Task R5_projects_view_is_required()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (role, _) = await CreateRoleAsync(admin, Permissions.DashboardView);
        var (_, email, _) = await CreateEmployeeAsync(admin, role);
        using var outsider = await factory.SignedInClientAsync(email, "First12345");

        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync(U($"/api/v1/nodes/{rootId}/report"))).StatusCode);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(U($"/api/v1/nodes/{rootId}/report"))).StatusCode);
    }

    [Fact]
    public async Task R6_the_demo_project_with_purchases_and_tasks_exports()
    {
        using var admin = await factory.AdminClientAsync();
        var tree = await TreeAsync(admin, new Guid("01970000-0000-7000-8005-000000000001"));
        var root = tree.GetProperty("nodes")[0].GetProperty("id").GetGuid();

        var response = await admin.GetAsync(U($"/api/v1/nodes/{root}/report"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var book = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        Assert.True(book.Worksheets.Count > 3);
        Assert.True(book.Worksheet("المشتريات").LastRowUsed()!.RowNumber() > 5);
    }
}
