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
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.CustomFields.CustomFieldsApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.CustomFields;

/// <summary>Spec 08 §7: definitions, the values of the five kinds of records, validation and the rules F1–F8.</summary>
[Collection(ApiCollection.Name)]
public sealed class CustomFieldsTests(ApiFactory factory)
{
    private static readonly string[] Duplicated = ["أ", "أ"];
    private static readonly string[] OneChoice = ["أ"];
    private static readonly string[] Other = ["ج"];
    private static readonly string[] BothChoices = ["أ", "ب"];

    [Fact]
    public async Task S0_the_demo_definitions_and_values_are_seeded()
    {
        using var admin = await factory.AdminClientAsync();

        var supplierFields = await (await admin.GetAsync(U("/api/v1/custom-fields?entity=supplier"))).JsonAsync();
        var all = await (await admin.GetAsync(U("/api/v1/custom-fields"))).JsonAsync();
        var suppliers = (await (await admin.GetAsync(U("/api/v1/suppliers?pageSize=200"))).JsonAsync()).GetProperty("items");
        var components = await (await admin.GetAsync(U("/api/v1/projects/01970000-0000-7000-8005-000000000001/tree"))).JsonAsync();

        Assert.True(all.GetArrayLength() >= 10);
        Assert.Equal(["الرقم الضريبي", "شروط الدفع"], supplierFields.EnumerateArray().Take(2).Select(f => f.GetProperty("label").GetString()!));
        Assert.True(supplierFields[0].GetProperty("showInList").GetBoolean());
        Assert.Contains(suppliers.EnumerateArray(), s => s.GetProperty("customFields").TryGetProperty(SeedTax.ToString(), out _));
        var graded = 0;
        foreach (var node in components.GetProperty("nodes").EnumerateArray().Take(60))
        {
            var values = await ValuesAsync(admin, "bom-node", node.GetProperty("id").GetGuid());
            graded += values.GetProperty("values").TryGetProperty(SeedGrade.ToString(), out _) ? 1 : 0;
        }

        Assert.True(graded > 0);
    }

    [Fact]
    public async Task S1_everyone_reads_definitions_but_only_admin_fields_writes_them_and_each_record_has_its_permission()
    {
        using var admin = await factory.AdminClientAsync();
        using var reader = await PersonAsync(factory, admin, Permissions.ProcurementView);
        using var fields = await PersonAsync(factory, admin, Permissions.AdminFields);
        using var buyer = await PersonAsync(factory, admin, Permissions.ProcurementView, Permissions.SuppliersManage);
        var (supplier, supplierETag, _) = await SupplierAsync(admin);
        var purchaseFlow = await PurchaseAsync(admin);
        var purchase = purchaseFlow.Id;
        var (field, _, _) = await DefineAsync(admin, "supplier", "text");

        // Definitions: anyone reads, only admin.fields writes.
        Assert.Equal(HttpStatusCode.OK, (await reader.Client.GetAsync(U("/api/v1/custom-fields"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reader.Client.PostAsJsonAsync(U("/api/v1/custom-fields"), new { entity = "supplier", type = "text", label = Unique("x") })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await fields.Client.PostAsJsonAsync(U("/api/v1/custom-fields"), new { entity = "supplier", type = "text", label = Unique("x") })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(reader.Client, HttpMethod.Delete, $"/api/v1/custom-fields/{field}", supplierETag)).StatusCode);

        // Values: read with the record's view permission, write with its edit permission.
        Assert.Equal(HttpStatusCode.OK, (await reader.Client.GetAsync(U($"/api/v1/custom-fields/values/supplier/{supplier}"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reader.Client.GetAsync(U($"/api/v1/custom-fields/values/material/{Guid.NewGuid()}"))).StatusCode);
        var refused = await SaveValuesAsync(reader.Client, "supplier", supplier, supplierETag, new() { [field] = "x" });
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("CustomField.Forbidden", await refused.ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.OK, (await SaveValuesAsync(buyer.Client, "supplier", supplier, supplierETag, new() { [field] = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SaveValuesAsync(buyer.Client, "purchase", purchase, purchaseFlow.ETag, new() { [SeedCostCenter] = "CC" })).StatusCode); // needs procurement.manage

        await DeleteDefinitionAsync(admin, field);
    }

    [Fact]
    public async Task S2_definitions_go_last_are_unique_and_never_change_their_type_F1_F2_F3()
    {
        using var admin = await factory.AdminClientAsync();
        var types = new Dictionary<string, string[]>
        {
            ["text"] = [], ["textarea"] = [], ["number"] = [], ["date"] = [], ["select"] = ["أ", "ب"], ["multiselect"] = ["أ", "ب"], ["checkbox"] = [], ["url"] = [],
        };
        var created = new List<(Guid Id, JsonElement Body)>();
        foreach (var (type, options) in types)
        {
            var (id, _, body) = await DefineAsync(admin, "operation", type, options: options);
            created.Add((id, body));
        }

        // Each went last: positions grow.
        var positions = created.Select(c => c.Body.GetProperty("position").GetInt32()).ToList();
        Assert.Equal(positions.Order(), positions);
        Assert.Equal(8, positions.Distinct().Count());

        // F1
        var label = created[0].Body.GetProperty("label").GetString();
        var duplicate = await admin.PostAsJsonAsync(U("/api/v1/custom-fields"), new { entity = "operation", type = "text", label });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("CustomField.LabelTaken", await duplicate.ProblemCodeAsync());
        Assert.Equal("CustomField.InvalidOptions", await (await admin.PostAsJsonAsync(U("/api/v1/custom-fields"), new { entity = "operation", type = "select", label = Unique("x") })).ProblemCodeAsync());
        Assert.Equal("CustomField.InvalidOptions", await (await admin.PostAsJsonAsync(U("/api/v1/custom-fields"), new { entity = "operation", type = "select", label = Unique("x"), options = Duplicated })).ProblemCodeAsync());
        Assert.Equal("CustomField.InvalidOptions", await (await admin.PostAsJsonAsync(U("/api/v1/custom-fields"), new { entity = "operation", type = "text", label = Unique("x"), options = OneChoice })).ProblemCodeAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(U("/api/v1/custom-fields"), new { entity = "operation", type = "text", label = " " })).StatusCode);

        // F3: an update changes the label, the options and the flags, never the type; a taken label is refused.
        var select = created.Single(c => c.Body.GetProperty("type").GetString() == "select");
        var etag = await ETagOfAsync(admin, $"/api/v1/custom-fields/{select.Id}");
        var updated = await SendAsync(admin, HttpMethod.Put, $"/api/v1/custom-fields/{select.Id}", etag, new { label = Unique("جديد"), required = true, options = Other, active = false, showInList = true, type = "text", entity = "supplier" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedBody = await updated.JsonAsync();
        Assert.Equal("select", updatedBody.GetProperty("type").GetString());
        Assert.Equal("operation", updatedBody.GetProperty("entity").GetString());
        Assert.Equal(Other, updatedBody.GetProperty("options").EnumerateArray().Select(o => o.GetString()!));
        Assert.False(updatedBody.GetProperty("active").GetBoolean());
        var taken = await SendAsync(admin, HttpMethod.Put, $"/api/v1/custom-fields/{select.Id}", updated.Headers.ETag!, new { label, required = false, options = Other, active = true, showInList = false });
        Assert.Equal("CustomField.LabelTaken", await taken.ProblemCodeAsync());

        foreach (var (id, _) in created)
        {
            await DeleteDefinitionAsync(admin, id);
        }
    }

    [Fact]
    public async Task S3_reordering_takes_the_whole_list_F2()
    {
        using var admin = await factory.AdminClientAsync();
        var a = await DefineAsync(admin, "material", "text");
        var b = await DefineAsync(admin, "material", "text");
        var current = (await (await admin.GetAsync(U("/api/v1/custom-fields?entity=material"))).JsonAsync()).EnumerateArray().Select(f => f.GetProperty("id").GetGuid()).ToList();

        var reversed = current.AsEnumerable().Reverse().ToList();
        var ok = await admin.PutAsJsonAsync(U("/api/v1/custom-fields/order"), new { entity = "material", ids = reversed });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(reversed, (await ok.JsonAsync()).EnumerateArray().Select(f => f.GetProperty("id").GetGuid()));
        Assert.Equal(reversed, (await (await admin.GetAsync(U("/api/v1/custom-fields?entity=material"))).JsonAsync()).EnumerateArray().Select(f => f.GetProperty("id").GetGuid()));

        Assert.Equal("CustomField.InvalidOrder", await (await admin.PutAsJsonAsync(U("/api/v1/custom-fields/order"), new { entity = "material", ids = reversed.Skip(1) })).ProblemCodeAsync());
        Assert.Equal("CustomField.InvalidOrder", await (await admin.PutAsJsonAsync(U("/api/v1/custom-fields/order"), new { entity = "material", ids = reversed.Append(reversed[0]) })).ProblemCodeAsync());
        Assert.Equal("CustomField.InvalidOrder", await (await admin.PutAsJsonAsync(U("/api/v1/custom-fields/order"), new { entity = "material", ids = reversed.Take(reversed.Count - 1).Append(Guid.NewGuid()) })).ProblemCodeAsync());

        await DeleteDefinitionAsync(admin, a.Id);
        await DeleteDefinitionAsync(admin, b.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/custom-fields/{a.Id}"))).StatusCode);
    }

    [Fact]
    public async Task S4_every_kind_of_record_saves_its_values_with_its_own_etag_F8()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, _) = await AddAsync(admin, root);
        var (supplier, _, _) = await SupplierAsync(admin);
        var purchase = await PurchaseAsync(admin);
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var (_, _, nodeForOperation) = await Production.ProductionApi.MakeComponentAsync(admin);
        var (operation, _, _) = await Production.ProductionApi.AddOpAsync(admin, nodeForOperation);

        var cases = new (string Entity, Guid Id, string Detail)[]
        {
            ("bom-node", node, $"/api/v1/nodes/{node}"),
            ("supplier", supplier, $"/api/v1/suppliers/{supplier}"),
            ("purchase", purchase.Id, $"/api/v1/purchases/{purchase.Id}"),
            ("material", card, $"/api/v1/materials/{card}"),
            ("operation", operation, $"/api/v1/operations/{operation}"),
        };

        foreach (var (entity, id, detail) in cases)
        {
            var (field, _, _) = await DefineAsync(admin, entity, "text");
            var etag = await ETagOfAsync(admin, detail);
            var values = new Dictionary<Guid, object?> { [field] = "قيمة " + entity };
            if (entity == "purchase")
            {
                values[SeedCostCenter] = "CC-1"; // the demo definition that is required for purchase requests
            }

            var saved = await SaveValuesAsync(admin, entity, id, etag, values);
            Assert.True(saved.StatusCode == HttpStatusCode.OK, $"{entity} → {(int)saved.StatusCode} {await saved.Content.ReadAsStringAsync()}");
            Assert.NotEqual(etag, saved.Headers.ETag);
            Assert.Equal("قيمة " + entity, (await saved.JsonAsync()).GetProperty("values").GetProperty(field.ToString()).GetString());

            // The record's detail carries them, and its ETag is the one the save returned.
            var read = await admin.GetAsync(U(detail));
            Assert.Equal("قيمة " + entity, (await read.JsonAsync()).GetProperty("customFields").GetProperty(field.ToString()).GetString());
            Assert.Equal(saved.Headers.ETag, read.Headers.ETag);
            Assert.Equal("قيمة " + entity, (await ValuesAsync(admin, entity, id)).GetProperty("values").GetProperty(field.ToString()).GetString());

            await DeleteDefinitionAsync(admin, field);
        }

        Assert.Equal("CustomField.RecordNotFound", await (await SaveValuesAsync(admin, "supplier", Guid.NewGuid(), new System.Net.Http.Headers.EntityTagHeaderValue("\"1\""), [])).ProblemCodeAsync());
    }

    [Fact]
    public async Task S5_values_are_checked_by_type_and_the_required_ones_must_be_there_F5_F6()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var text = (await DefineAsync(admin, "supplier", "text")).Id;
        var number = (await DefineAsync(admin, "supplier", "number")).Id;
        var date = (await DefineAsync(admin, "supplier", "date")).Id;
        var select = (await DefineAsync(admin, "supplier", "select", options: ["EXW", "FOB"])).Id;
        var multi = (await DefineAsync(admin, "supplier", "multiselect", options: ["أ", "ب"])).Id;
        var check = (await DefineAsync(admin, "supplier", "checkbox")).Id;
        var url = (await DefineAsync(admin, "supplier", "url")).Id;
        Guid[] all = [text, number, date, select, multi, check, url];

        async Task<HttpResponseMessage> SaveAsync(Dictionary<Guid, object?> values) =>
            await SaveValuesAsync(admin, "supplier", supplier, await ETagOfAsync(admin, $"/api/v1/suppliers/{supplier}"), values);

        var good = await SaveAsync(new()
        {
            [text] = "نص", [number] = 12.5, [date] = "2026-11-27", [select] = "FOB", [multi] = BothChoices, [check] = true, [url] = "https://example.com",
        });
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        var values = (await good.JsonAsync()).GetProperty("values");
        Assert.Equal(12.5m, values.GetProperty(number.ToString()).GetDecimal());
        Assert.Equal(2, values.GetProperty(multi.ToString()).GetArrayLength());

        // Each wrong value is a 400 that names its field.
        foreach (var (field, bad) in new (Guid, object)[]
                 {
                     (number, "12"), (date, "27/11/2026"), (select, "CIF"), (multi, new[] { "أ", "ج" }), (check, "نعم"), (url, "example.com"), (text, new string('x', 501)),
                 })
        {
            var refused = await SaveAsync(new() { [field] = bad });
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal("CustomField.InvalidValue", await refused.ProblemCodeAsync());
        }

        Assert.Equal("CustomField.UnknownField", await (await SaveAsync(new() { [Guid.NewGuid()] = "x" })).ProblemCodeAsync());

        // Null and empty clear a value; a field left out is cleared too (F7).
        var cleared = await SaveAsync(new() { [text] = null, [multi] = Array.Empty<string>(), [number] = 1 });
        var after = (await cleared.JsonAsync()).GetProperty("values");
        Assert.False(after.TryGetProperty(text.ToString(), out _));
        Assert.False(after.TryGetProperty(multi.ToString(), out _));
        Assert.False(after.TryGetProperty(select.ToString(), out _));
        Assert.True(after.TryGetProperty(number.ToString(), out _));

        // F6: an active required field must have a value.
        var (required, _, requiredBody) = await DefineAsync(admin, "supplier", "text", required: true);
        var missing = await SaveAsync(new() { [number] = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal("CustomField.Required", await missing.ProblemCodeAsync());
        Assert.Contains(requiredBody.GetProperty("label").GetString()!, (await Problem.ReadAsync(missing)).Root.GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(new() { [number] = 2, [required] = "ok" })).StatusCode);
        Assert.Empty((await ValuesAsync(admin, "supplier", supplier)).GetProperty("missing").EnumerateArray());

        foreach (var id in all.Append(required))
        {
            await DeleteDefinitionAsync(admin, id);
        }
    }

    [Fact]
    public async Task S6_a_deactivated_field_is_not_required_and_a_deleted_ones_value_stays_F4_F7()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var (kept, _, _) = await DefineAsync(admin, "supplier", "text");
        var (required, requiredETag, requiredBody) = await DefineAsync(admin, "supplier", "text", required: true);

        async Task<HttpResponseMessage> SaveAsync(Dictionary<Guid, object?> values) =>
            await SaveValuesAsync(admin, "supplier", supplier, await ETagOfAsync(admin, $"/api/v1/suppliers/{supplier}"), values);

        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(new() { [kept] = "محفوظ", [required] = "x" })).StatusCode);

        // Deactivate the required field: it is no longer required, and its key is refused on save, but the stored value stays.
        var deactivated = await SendAsync(admin, HttpMethod.Put, $"/api/v1/custom-fields/{required}", requiredETag, new { label = requiredBody.GetProperty("label").GetString(), required = true, options = Array.Empty<string>(), active = false });
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.Equal("CustomField.UnknownField", await (await SaveAsync(new() { [kept] = "محفوظ", [required] = "y" })).ProblemCodeAsync());
        var withoutIt = await SaveAsync(new() { [kept] = "محفوظ 2" });
        Assert.Equal(HttpStatusCode.OK, withoutIt.StatusCode);
        var values = (await withoutIt.JsonAsync()).GetProperty("values");
        Assert.Equal("x", values.GetProperty(required.ToString()).GetString()); // kept as it was

        // Delete the other field: its value stays in the record, hidden from the definitions, and survives later saves.
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(admin, HttpMethod.Delete, $"/api/v1/custom-fields/{kept}", await ETagOfAsync(admin, $"/api/v1/custom-fields/{kept}"))).StatusCode);
        Assert.Equal("محفوظ 2", (await ValuesAsync(admin, "supplier", supplier)).GetProperty("values").GetProperty(kept.ToString()).GetString());
        var again = await SaveAsync([]);
        Assert.Equal("محفوظ 2", (await again.JsonAsync()).GetProperty("values").GetProperty(kept.ToString()).GetString());

        await DeleteDefinitionAsync(admin, required);
    }

    [Fact]
    public async Task S7_stale_versions_are_refused_and_changes_are_audited_F8()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, etag, _) = await SupplierAsync(admin);
        var (field, fieldETag, _) = await DefineAsync(admin, "supplier", "text");

        var first = await SaveValuesAsync(admin, "supplier", supplier, etag, new() { [field] = "أول" });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SaveValuesAsync(admin, "supplier", supplier, etag, new() { [field] = "ثاني" })).StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionRequired, (await SaveValuesAsync(admin, "supplier", supplier, null, new() { [field] = "ثاني" })).StatusCode);

        // The same for a definition: a second edit with the old ETag is refused.
        var edited = await SendAsync(admin, HttpMethod.Put, $"/api/v1/custom-fields/{field}", fieldETag, new { label = Unique("اسم"), required = false });
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SendAsync(admin, HttpMethod.Put, $"/api/v1/custom-fields/{field}", fieldETag, new { label = Unique("آخر"), required = false })).StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == field && e.Entity == "custom.field_definitions" && e.Action == AuditAction.Insert));
        Assert.True(await db.Set<AuditLogEntry>().AnyAsync(e => e.EntityId == supplier && e.Entity == "procurement.suppliers" && e.Action == AuditAction.Update));

        await DeleteDefinitionAsync(admin, field);
    }

    [Fact]
    public async Task S8_the_list_screens_carry_the_values_of_their_columns()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (card, etag, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var (field, _, _) = await DefineAsync(admin, "material", "text");
        Assert.Equal(HttpStatusCode.OK, (await SaveValuesAsync(admin, "material", card, etag, new() { [field] = "A-01-03" })).StatusCode);

        var cards = await (await admin.GetAsync(U($"/api/v1/materials?q={Uri.EscapeDataString((await MaterialBodyAsync(admin, card)).GetProperty("code").GetString()!)}"))).JsonAsync();
        var item = Assert.Single(cards.GetProperty("items").EnumerateArray());

        Assert.Equal("A-01-03", item.GetProperty("customFields").GetProperty(field.ToString()).GetString());
        await DeleteDefinitionAsync(admin, field);
    }
}
