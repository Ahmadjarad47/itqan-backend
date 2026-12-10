using System.Net;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Storage;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Files;

/// <summary>Spec 18 §7, V1: a DWG is converted to DXF in the background; here the processor runs by hand with a fake converter.</summary>
[Collection(ApiCollection.Name)]
public sealed class DwgPreviewTests(ApiFactory factory)
{
    [Fact]
    public async Task A_pending_dwg_becomes_ready_and_its_dxf_is_served_V1()
    {
        factory.Dwg.Fail = false;
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (id, _, uploaded) = await UploadedAsync(admin, "bom-node", node, "base.dwg");
        Assert.Equal("pending", uploaded.GetProperty("previewStatus").GetString());
        var early = await admin.GetAsync(U($"/api/v1/files/{id}/preview"));
        Assert.Equal(HttpStatusCode.NotFound, early.StatusCode);
        Assert.Equal("File.NoPreview", await early.ProblemCodeAsync());

        await DrainAsync();

        Assert.Equal("ready", (await (await admin.GetAsync(U($"/api/v1/files/{id}"))).JsonAsync()).GetProperty("previewStatus").GetString());
        var preview = await admin.GetAsync(U($"/api/v1/files/{id}/preview"));
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal(FakeDwgConverter.Dxf, await preview.Content.ReadAsByteArrayAsync());
        Assert.Equal("application/dxf", preview.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", preview.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("base.dxf", preview.Content.Headers.ContentDisposition.FileNameStar ?? preview.Content.Headers.ContentDisposition.FileName);
        Assert.Equal("nosniff", preview.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("sandbox", preview.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/files/{id}/content"))).StatusCode); // the original stays
    }

    [Fact]
    public async Task Deleting_the_file_deletes_the_dxf_copy_too_V1()
    {
        factory.Dwg.Fail = false;
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "a.dwg");
        await DrainAsync();
        var key = await PreviewKeyAsync(id);
        Assert.True(await ObjectExistsAsync(key));
        var etag = await ETagOfAsync(admin, $"/api/v1/files/{id}"); // the worker changed the row after the upload

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/files/{id}", etag)).StatusCode);

        Assert.False(await ObjectExistsAsync(key));
    }

    [Fact]
    public async Task A_conversion_that_fails_marks_the_file_failed_and_keeps_the_original_V1()
    {
        factory.Dwg.Fail = true;
        try
        {
            using var admin = await factory.AdminClientAsync();
            var (_, root, _, _) = await CreateProjectAsync(admin);
            var (node, _, _) = await AddAsync(admin, root);
            var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "broken.dwg");

            await DrainAsync();

            Assert.Equal("failed", (await (await admin.GetAsync(U($"/api/v1/files/{id}"))).JsonAsync()).GetProperty("previewStatus").GetString());
            var preview = await admin.GetAsync(U($"/api/v1/files/{id}/preview"));
            Assert.Equal(HttpStatusCode.NotFound, preview.StatusCode);
            Assert.Equal("File.NoPreview", await preview.ProblemCodeAsync());
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(U($"/api/v1/files/{id}/content"))).StatusCode);
        }
        finally
        {
            factory.Dwg.Fail = false;
        }
    }

    [Fact]
    public async Task A_file_that_is_not_a_dwg_has_no_preview_V1()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (id, _, uploaded) = await UploadedAsync(admin, "bom-node", node, "plan.pdf");

        await DrainAsync();

        Assert.Equal("none", uploaded.GetProperty("previewStatus").GetString());
        Assert.Equal("File.NoPreview", await (await admin.GetAsync(U($"/api/v1/files/{id}/preview"))).ProblemCodeAsync());
    }

    [Fact]
    public async Task The_preview_needs_the_view_permission_and_a_signed_in_caller_V1()
    {
        factory.Dwg.Fail = false;
        using var admin = await factory.AdminClientAsync();
        using var viewer = await PersonAsync(factory, admin, Permissions.ProjectsView);
        using var nobody = await PersonAsync(factory, admin, Permissions.DashboardView);
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (id, _, _) = await UploadedAsync(admin, "bom-node", node, "v.dwg");
        await DrainAsync();

        Assert.Equal(HttpStatusCode.OK, (await viewer.Client.GetAsync(U($"/api/v1/files/{id}/preview"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.Client.GetAsync(U($"/api/v1/files/{id}/preview"))).StatusCode);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(U($"/api/v1/files/{id}/preview"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/files/{Guid.NewGuid()}/preview"))).StatusCode);
    }

    /// <summary>Runs the processor until no file is pending (other tests leave pending rows too).</summary>
    private async Task DrainAsync()
    {
        for (var i = 0; i < 200; i++)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<DwgPreviewProcessor>().ProcessNextAsync(CancellationToken.None);
            Assert.NotEqual(DwgPreviewOutcome.StorageUnavailable, outcome);
            if (outcome == DwgPreviewOutcome.Idle)
            {
                return;
            }
        }

        Assert.Fail("The pending files did not run out.");
    }

    private async Task<string> PreviewKeyAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await db.Attachments.IgnoreQueryFilters().Where(a => a.Id == id).Select(a => a.PreviewKey).SingleAsync())!;
    }

    private async Task<bool> ObjectExistsAsync(string key)
    {
        var opened = await factory.Services.GetRequiredService<IFileStorage>().OpenReadAsync(key, CancellationToken.None);
        if (opened.IsSuccess)
        {
            await opened.Value.DisposeAsync();
        }

        return opened.IsSuccess;
    }
}
