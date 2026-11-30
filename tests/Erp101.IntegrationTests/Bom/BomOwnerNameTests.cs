using System.Net;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Bom;

/// <summary>A component carries its owner's name, so its screens need not list the employees.</summary>
[Collection(ApiCollection.Name)]
public sealed class BomOwnerNameTests(ApiFactory factory)
{
    [Fact]
    public async Task The_tree_and_the_component_carry_the_owner_name_or_null_without_one()
    {
        using var admin = await factory.AdminClientAsync();
        var people = await (await admin.GetAsync(U("/api/v1/employees?pageSize=1"))).JsonAsync();
        var owner = people.GetProperty("items")[0];
        var (project, root, _, _) = await CreateProjectAsync(admin);

        var created = await AddChildAsync(admin, root, ownerId: owner.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var child = await created.JsonAsync();
        var read = await (await admin.GetAsync(U($"/api/v1/nodes/{child.GetProperty("id").GetGuid()}"))).JsonAsync();
        var tree = await TreeAsync(admin, project);

        var expected = owner.GetProperty("name").GetString();
        Assert.Equal(expected, child.GetProperty("ownerName").GetString());
        Assert.Equal(expected, read.GetProperty("ownerName").GetString());
        var nodes = tree.GetProperty("nodes").EnumerateArray().ToList();
        Assert.Equal(expected, nodes[1].GetProperty("ownerName").GetString());
        Assert.Equal(JsonValueKind.Null, nodes[0].GetProperty("ownerName").ValueKind);
    }
}
