using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Bom;

/// <summary>Spec 13 §8: scenarios 1 to 4 and 10 (classification, versions, relations and the compulsory compatibility matrix).</summary>
[Collection(ApiCollection.Name)]
public sealed class VersioningTests(ApiFactory factory)
{
    private static readonly string[] Criteria = ["development", "market-availability"];

    private static Task<HttpResponseMessage> ClassifyAsync(
        HttpClient client, Guid id, EntityTagHeaderValue etag, string? variability, string? role, object? compatibility = null) =>
        SendAsync(client, HttpMethod.Put, $"/api/v1/nodes/{id}/classification", etag, new
        {
            variability,
            criteria = Criteria,
            note = "",
            influenceRole = role,
            compatibility,
        });

    /// <summary>A node classified as variable with its role, and its first version.</summary>
    private static async Task<(Guid Id, string Code, EntityTagHeaderValue ETag, Guid V1)> VariableAsync(HttpClient client, Guid parent, string role)
    {
        var (id, code, etag) = await AddAsync(client, parent);
        var response = await ClassifyAsync(client, id, etag, "variable", role);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var versions = await (await client.GetAsync(U($"/api/v1/nodes/{id}/versions"))).JsonAsync();
        return (id, code, response.Headers.ETag!, versions[0].GetProperty("id").GetGuid());
    }

    private static Task<HttpResponseMessage> ImpactAsync(HttpClient client, Guid projectId, Guid influencer, Guid affected, object? pairs = null) =>
        client.PostAsJsonAsync(U($"/api/v1/projects/{projectId}/impacts"), new
        {
            influencerNodeId = influencer,
            affectedNodeId = affected,
            description = "الكاميرا بتحدد قاعدة التثبيت",
            pairs,
        });

    private static Task<HttpResponseMessage> AddVersionAsync(HttpClient client, Guid nodeId, object? compatibility = null) =>
        client.PostAsJsonAsync(U($"/api/v1/nodes/{nodeId}/versions"), new { description = "إصدار جديد", compatibility });

    [Fact]
    public async Task C1_a_node_that_becomes_variable_gets_v1_and_a_fixed_one_takes_no_version()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (id, code, etag) = await AddAsync(admin, rootId);

        var refused = await AddVersionAsync(admin, id);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("BomNode.NotVariable", await refused.ProblemCodeAsync());

        var classified = await ClassifyAsync(admin, id, etag, "variable", "influencer");
        Assert.Equal(HttpStatusCode.OK, classified.StatusCode);
        var body = await classified.JsonAsync();
        Assert.Equal("variable", body.GetProperty("variability").GetString());
        Assert.Equal("influencer", body.GetProperty("influenceRole").GetString());

        var versions = await (await admin.GetAsync(U($"/api/v1/nodes/{id}/versions"))).JsonAsync();
        Assert.Equal(1, versions.GetArrayLength());
        Assert.Equal($"{code}_v1", versions[0].GetProperty("code").GetString()); // C14

        var second = await AddVersionAsync(admin, id);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal($"{code}_v2", (await second.JsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task C2_a_variable_node_with_two_active_versions_cannot_go_back_to_fixed()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, rootId, _, _) = await CreateProjectAsync(admin);
        var (id, _, etag, _) = await VariableAsync(admin, rootId, "influencer");
        Assert.Equal(HttpStatusCode.Created, (await AddVersionAsync(admin, id)).StatusCode);

        var refused = await ClassifyAsync(admin, id, await ETagOfAsync(admin, $"/api/v1/nodes/{id}"), "fixed", "influencer");

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("BomNode.HasVersions", await refused.ProblemCodeAsync());
        Assert.NotNull(etag);
    }

    [Fact]
    public async Task C4_a_relation_goes_from_an_influencer_to_an_affected_in_the_same_project_and_the_role_is_locked_by_it()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (camera, _, cameraTag) = await AddAsync(admin, rootId);
        var (mount, _, mountTag) = await AddAsync(admin, rootId);
        Assert.Equal(HttpStatusCode.OK, (await ClassifyAsync(admin, camera, cameraTag, "fixed", "influencer")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ClassifyAsync(admin, mount, mountTag, "fixed", "affected")).StatusCode);

        var reversed = await ImpactAsync(admin, projectId, mount, camera);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, reversed.StatusCode);
        Assert.Equal("NodeImpact.InvalidRoles", await reversed.ProblemCodeAsync());

        var made = await ImpactAsync(admin, projectId, camera, mount);
        Assert.Equal(HttpStatusCode.Created, made.StatusCode);
        var again = await ImpactAsync(admin, projectId, camera, mount);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var locked = await ClassifyAsync(admin, camera, await ETagOfAsync(admin, $"/api/v1/nodes/{camera}"), "fixed", "affected");
        Assert.Equal(HttpStatusCode.Conflict, locked.StatusCode);
        Assert.Equal("BomNode.HasImpacts", await locked.ProblemCodeAsync());
    }

    [Fact]
    public async Task C6_two_variable_components_need_their_whole_matrix_and_a_new_version_must_come_with_its_compatibility()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var camera = await VariableAsync(admin, rootId, "influencer");
        var mount = await VariableAsync(admin, rootId, "affected");

        var without = await ImpactAsync(admin, projectId, camera.Id, mount.Id);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, without.StatusCode);
        Assert.Equal("Compatibility.Incomplete", await without.ProblemCodeAsync());

        var made = await ImpactAsync(admin, projectId, camera.Id, mount.Id, new[] { new { influencerVersionId = camera.V1, affectedVersionId = mount.V1 } });
        Assert.Equal(HttpStatusCode.Created, made.StatusCode);

        // C7: camera v2 alone is refused, with the mount version it goes with it is saved.
        var bare = await AddVersionAsync(admin, camera.Id);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bare.StatusCode);
        Assert.Equal("Compatibility.Incomplete", await bare.ProblemCodeAsync());
        var withMatrix = await AddVersionAsync(admin, camera.Id, new[] { new { nodeId = mount.Id, versionIds = new[] { mount.V1 } } });
        Assert.Equal(HttpStatusCode.Created, withMatrix.StatusCode);

        // The mount's v2 has to be compatible with a camera version too (both directions are covered).
        var mountV2Bare = await AddVersionAsync(admin, mount.Id);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mountV2Bare.StatusCode);
        var cameraVersions = await (await admin.GetAsync(U($"/api/v1/nodes/{camera.Id}/versions"))).JsonAsync();
        var cameraV2 = cameraVersions[1].GetProperty("id").GetGuid();
        var mountV2 = await AddVersionAsync(admin, mount.Id, new[] { new { nodeId = camera.Id, versionIds = new[] { cameraV2 } } });
        Assert.Equal(HttpStatusCode.Created, mountV2.StatusCode);

        var impacts = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}/impacts"))).JsonAsync();
        Assert.Equal(1, impacts.GetArrayLength());
        Assert.Equal(3, impacts[0].GetProperty("pairs").GetArrayLength()); // v1-v1, v2-v1, v2-v2
    }

    [Fact]
    public async Task C8_replacing_the_matrix_or_retiring_a_version_cannot_leave_a_version_without_a_partner()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var camera = await VariableAsync(admin, rootId, "influencer");
        var mount = await VariableAsync(admin, rootId, "affected");
        var made = await ImpactAsync(admin, projectId, camera.Id, mount.Id, new[] { new { influencerVersionId = camera.V1, affectedVersionId = mount.V1 } });
        var impactId = (await made.JsonAsync()).GetProperty("id").GetGuid();
        var v2 = await (await AddVersionAsync(admin, camera.Id, new[] { new { nodeId = mount.Id, versionIds = new[] { mount.V1 } } })).JsonAsync();

        var empty = await SendAsync(admin, HttpMethod.Put, $"/api/v1/impacts/{impactId}/compatibility",
            await ETagOfAsync(admin, $"/api/v1/impacts/{impactId}/compatibility"), new { pairs = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        Assert.Equal("Compatibility.Incomplete", await empty.ProblemCodeAsync());

        var wrongSide = await SendAsync(admin, HttpMethod.Put, $"/api/v1/impacts/{impactId}/compatibility",
            await ETagOfAsync(admin, $"/api/v1/impacts/{impactId}/compatibility"),
            new { pairs = new[] { new { influencerVersionId = mount.V1, affectedVersionId = camera.V1 } } });
        Assert.Equal("Compatibility.NotLinked", await wrongSide.ProblemCodeAsync()); // C5

        // Mount v2 goes only with camera v2, so retiring camera v2 would leave mount v2 without a partner.
        var cameraV2 = v2.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Created, (await AddVersionAsync(admin, mount.Id, new[] { new { nodeId = camera.Id, versionIds = new[] { cameraV2 } } })).StatusCode);
        var retire = await SendAsync(admin, HttpMethod.Put, $"/api/v1/versions/{cameraV2}", await VersionTagAsync(admin, camera.Id, cameraV2),
            new { description = "", materialId = (Guid?)null, retired = true });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, retire.StatusCode);
        Assert.Equal("Compatibility.Incomplete", await retire.ProblemCodeAsync());
    }

    [Fact]
    public async Task C3_a_version_can_be_deleted_when_it_is_not_the_last_active_one_and_its_pairs_go_with_it()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var camera = await VariableAsync(admin, rootId, "influencer");
        var mount = await VariableAsync(admin, rootId, "affected");
        await ImpactAsync(admin, projectId, camera.Id, mount.Id, new[] { new { influencerVersionId = camera.V1, affectedVersionId = mount.V1 } });
        var v2 = (await (await AddVersionAsync(admin, camera.Id, new[] { new { nodeId = mount.Id, versionIds = new[] { mount.V1 } } })).JsonAsync()).GetProperty("id").GetGuid();

        var last = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/versions/{mount.V1}", await VersionTagAsync(admin, mount.Id, mount.V1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, last.StatusCode); // the only active mount version

        var deleted = await SendAsync(admin, HttpMethod.Delete, $"/api/v1/versions/{v2}", await VersionTagAsync(admin, camera.Id, v2));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var impacts = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}/impacts"))).JsonAsync();
        Assert.Equal(1, impacts[0].GetProperty("pairs").GetArrayLength());
    }

    [Fact]
    public async Task A_fixed_influencer_does_not_constrain_a_variable_affected_node_and_the_flat_items_table_shows_the_picture()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (cable, cableCode, cableTag) = await AddAsync(admin, rootId);
        await ClassifyAsync(admin, cable, cableTag, "fixed", "influencer");
        var mount = await VariableAsync(admin, rootId, "affected");

        var made = await ImpactAsync(admin, projectId, cable, mount.Id);
        Assert.Equal(HttpStatusCode.Created, made.StatusCode); // no matrix needed: one end is fixed
        Assert.Equal(HttpStatusCode.Created, (await AddVersionAsync(admin, mount.Id)).StatusCode);

        var items = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}/items"))).JsonAsync();
        var row = items.EnumerateArray().Single(i => i.GetProperty("code").GetString() == mount.Code);
        Assert.Equal(1, row.GetProperty("level").GetInt32());
        Assert.Equal("variable", row.GetProperty("variability").GetString());
        Assert.Equal(2, row.GetProperty("versions").GetArrayLength());
        Assert.Equal(1, row.GetProperty("impactCount").GetInt32());
        Assert.Equal("influencer", items.EnumerateArray().Single(i => i.GetProperty("code").GetString() == cableCode).GetProperty("influenceRole").GetString());
    }

    [Fact]
    public async Task C4_a_node_that_is_both_can_be_affected_by_one_and_influence_another_but_a_loop_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (sensor, _, sensorTag) = await AddAsync(admin, rootId);
        var (camera, _, cameraTag) = await AddAsync(admin, rootId);
        var (mount, _, mountTag) = await AddAsync(admin, rootId);
        Assert.Equal(HttpStatusCode.OK, (await ClassifyAsync(admin, sensor, sensorTag, "fixed", "both")).StatusCode);
        var both = await ClassifyAsync(admin, camera, cameraTag, "fixed", "both");
        Assert.Equal(HttpStatusCode.OK, both.StatusCode);
        Assert.Equal("both", (await both.JsonAsync()).GetProperty("influenceRole").GetString());
        Assert.Equal(HttpStatusCode.OK, (await ClassifyAsync(admin, mount, mountTag, "fixed", "affected")).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await ImpactAsync(admin, projectId, sensor, camera)).StatusCode); // camera affected
        Assert.Equal(HttpStatusCode.Created, (await ImpactAsync(admin, projectId, camera, mount)).StatusCode); // camera influencer

        // camera → sensor closes the loop sensor → camera → sensor, and so would anything driven by the camera.
        var direct = await ImpactAsync(admin, projectId, camera, sensor);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, direct.StatusCode);
        Assert.Equal("NodeImpact.Cycle", await direct.ProblemCodeAsync());

        var items = await (await admin.GetAsync(U($"/api/v1/projects/{projectId}/items"))).JsonAsync();
        var cameraRow = items.EnumerateArray().Single(i => i.GetProperty("nodeId").GetGuid() == camera);
        Assert.Equal("both", cameraRow.GetProperty("influenceRole").GetString());
        Assert.Equal(2, cameraRow.GetProperty("impactCount").GetInt32());
    }

    [Fact]
    public async Task C4_the_role_can_change_while_it_still_fits_every_relation_of_the_node()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var (camera, _, cameraTag) = await AddAsync(admin, rootId);
        var (mount, _, mountTag) = await AddAsync(admin, rootId);
        Assert.Equal(HttpStatusCode.OK, (await ClassifyAsync(admin, camera, cameraTag, "fixed", "influencer")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ClassifyAsync(admin, mount, mountTag, "fixed", "affected")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await ImpactAsync(admin, projectId, camera, mount)).StatusCode);

        // influencer → both keeps the relation valid.
        var widened = await ClassifyAsync(admin, camera, await ETagOfAsync(admin, $"/api/v1/nodes/{camera}"), "fixed", "both");
        Assert.Equal(HttpStatusCode.OK, widened.StatusCode);

        // both → affected would leave the camera on the influencer end of a relation.
        var narrowed = await ClassifyAsync(admin, camera, await ETagOfAsync(admin, $"/api/v1/nodes/{camera}"), "fixed", "affected");
        Assert.Equal(HttpStatusCode.Conflict, narrowed.StatusCode);
        Assert.Equal("BomNode.HasImpacts", await narrowed.ProblemCodeAsync());

        // both → influencer is fine again.
        var back = await ClassifyAsync(admin, camera, await ETagOfAsync(admin, $"/api/v1/nodes/{camera}"), "fixed", "influencer");
        Assert.Equal(HttpStatusCode.OK, back.StatusCode);
    }

    [Fact]
    public async Task C6_a_chain_through_a_variable_node_that_is_both_needs_a_full_matrix_on_each_link()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, rootId, _, _) = await CreateProjectAsync(admin);
        var sensor = await VariableAsync(admin, rootId, "influencer");
        var camera = await VariableAsync(admin, rootId, "both");
        var mount = await VariableAsync(admin, rootId, "affected");

        Assert.Equal(HttpStatusCode.Created, (await ImpactAsync(admin, projectId, sensor.Id, camera.Id,
            new[] { new { influencerVersionId = sensor.V1, affectedVersionId = camera.V1 } })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await ImpactAsync(admin, projectId, camera.Id, mount.Id,
            new[] { new { influencerVersionId = camera.V1, affectedVersionId = mount.V1 } })).StatusCode);

        // camera v2 must say which sensor versions it goes with AND which mount versions.
        var halfMatrix = await AddVersionAsync(admin, camera.Id, new[] { new { nodeId = sensor.Id, versionIds = new[] { sensor.V1 } } });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, halfMatrix.StatusCode);
        Assert.Equal("Compatibility.Incomplete", await halfMatrix.ProblemCodeAsync());

        var full = await AddVersionAsync(admin, camera.Id, new object[]
        {
            new { nodeId = sensor.Id, versionIds = new[] { sensor.V1 } },
            new { nodeId = mount.Id, versionIds = new[] { mount.V1 } },
        });
        Assert.Equal(HttpStatusCode.Created, full.StatusCode);
    }

    private static async Task<EntityTagHeaderValue> VersionTagAsync(HttpClient client, Guid nodeId, Guid versionId)
    {
        var response = await client.GetAsync(U($"/api/v1/nodes/{nodeId}/versions"));
        var versions = await response.JsonAsync();
        var version = versions.EnumerateArray().Single(v => v.GetProperty("id").GetGuid() == versionId).GetProperty("version").GetUInt32();
        return new EntityTagHeaderValue($"\"{version}\"");
    }
}
