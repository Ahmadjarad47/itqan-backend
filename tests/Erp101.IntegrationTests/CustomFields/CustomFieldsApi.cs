using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.CustomFields;

/// <summary>Helpers over the part 08 endpoints. Labels get a random suffix so tests never collide.</summary>
internal static class CustomFieldsApi
{
    /// <summary>The demo definition ids of the seed (spec 08 §6).</summary>
    public static readonly Guid SeedGrade = new("01970000-0000-7000-800f-000000000002");
    public static readonly Guid SeedTax = new("01970000-0000-7000-800f-000000000005");
    public static readonly Guid SeedCostCenter = new("01970000-0000-7000-800f-000000000007");

    public static async Task<(Guid Id, EntityTagHeaderValue ETag, JsonElement Body)> DefineAsync(
        HttpClient client, string entity, string type, string? label = null, string[]? options = null, bool required = false, bool active = true)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/custom-fields"), new
        {
            entity,
            type,
            label = label ?? Unique("حقل"),
            required,
            options = options ?? [],
            placeholder = "",
            unit = "",
            active,
            showInList = false,
        });
        Assert.True(response.StatusCode == HttpStatusCode.Created, $"define {type} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var body = await response.JsonAsync();
        return (body.GetProperty("id").GetGuid(), response.Headers.ETag!, body);
    }

    public static async Task DeleteDefinitionAsync(HttpClient client, Guid id)
    {
        var etag = await ETagOfAsync(client, $"/api/v1/custom-fields/{id}");
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(client, HttpMethod.Delete, $"/api/v1/custom-fields/{id}", etag)).StatusCode);
    }

    public static Task<HttpResponseMessage> SaveValuesAsync(HttpClient client, string entity, Guid recordId, EntityTagHeaderValue? etag, Dictionary<Guid, object?> values) =>
        SendAsync(client, HttpMethod.Put, $"/api/v1/custom-fields/values/{entity}/{recordId}", etag, new { values = values.ToDictionary(v => v.Key.ToString(), v => v.Value) });

    public static async Task<JsonElement> ValuesAsync(HttpClient client, string entity, Guid recordId)
    {
        var response = await client.GetAsync(U($"/api/v1/custom-fields/values/{entity}/{recordId}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }
}
