using System.Text.Json;
using Erp101.Domain.CustomFields;

namespace Erp101.Domain.UnitTests.CustomFields;

public sealed class CustomFieldsTests
{
    private static readonly string[] BothChoices = ["دهان", "غلفنة"];
    private static readonly string[] OneChoice = ["أ"];

    private static FieldDefinitionData Data(string label = "حقل", bool required = false, string[]? options = null, bool active = true) =>
        new(label, required, options ?? [], string.Empty, string.Empty, active, false);

    private static FieldDefinition Def(CustomFieldType type, string label = "حقل", bool required = false, string[]? options = null, bool active = true, int position = 1) =>
        FieldDefinition.Create(CustomFieldEntity.Supplier, type, Data(label, required, options, active), position).Value;

    private static Dictionary<string, JsonElement> Values(params (FieldDefinition Field, object? Value)[] values) =>
        values.ToDictionary(v => CustomFieldValues.Key(v.Field), v => JsonSerializer.SerializeToElement(v.Value));

    private static Domain.Common.Result<IReadOnlyDictionary<string, JsonElement>> Save(
        FieldDefinition[] definitions, IReadOnlyDictionary<string, JsonElement> incoming, IReadOnlyDictionary<string, JsonElement>? existing = null) =>
        CustomFieldValues.Save(definitions, existing ?? CustomFieldValues.None, incoming);

    [Fact]
    public void A_definition_keeps_its_label_trimmed_and_goes_at_its_position_F1_F2()
    {
        var field = Def(CustomFieldType.Text, "  الرقم الضريبي ", position: 3);

        Assert.Equal("الرقم الضريبي", field.Label);
        Assert.Equal(3, field.Position);
        Assert.Equal(CustomFieldEntity.Supplier, field.Entity);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_label_is_refused_F1(string label)
    {
        Assert.Equal("CustomField.InvalidLabel", FieldDefinition.Create(CustomFieldEntity.Supplier, CustomFieldType.Text, Data(label), 1).Error.Code);
        Assert.Equal("CustomField.InvalidLabel", FieldDefinition.Create(CustomFieldEntity.Supplier, CustomFieldType.Text, Data(new string('x', 101)), 1).Error.Code);
    }

    [Fact]
    public void Only_lists_have_options_and_they_must_be_distinct_F1()
    {
        Assert.True(FieldDefinition.Create(CustomFieldEntity.Material, CustomFieldType.Select, Data(options: ["أ", "ب"]), 1).IsSuccess);
        Assert.True(FieldDefinition.Create(CustomFieldEntity.Material, CustomFieldType.Multiselect, Data(options: ["أ"]), 1).IsSuccess);

        Assert.Equal("CustomField.InvalidOptions", FieldDefinition.Create(CustomFieldEntity.Material, CustomFieldType.Select, Data(), 1).Error.Code);
        Assert.Equal("CustomField.InvalidOptions", FieldDefinition.Create(CustomFieldEntity.Material, CustomFieldType.Select, Data(options: ["أ", "أ"]), 1).Error.Code);
        Assert.Equal("CustomField.InvalidOptions", FieldDefinition.Create(CustomFieldEntity.Material, CustomFieldType.Select, Data(options: [" "]), 1).Error.Code);
        Assert.Equal("CustomField.InvalidOptions", FieldDefinition.Create(CustomFieldEntity.Material, CustomFieldType.Text, Data(options: ["أ"]), 1).Error.Code);
        Assert.Equal(
            "CustomField.InvalidOptions",
            FieldDefinition.Create(CustomFieldEntity.Material, CustomFieldType.Select, Data(options: [.. Enumerable.Range(0, 51).Select(i => $"خيار {i}")]), 1).Error.Code);
    }

    [Fact]
    public void An_update_changes_everything_but_the_entity_and_the_type_F3()
    {
        var field = Def(CustomFieldType.Select, options: ["أ", "ب"]);

        Assert.True(field.Update(new FieldDefinitionData("اسم جديد", true, ["ج"], "مثال", "كغ", false, true)).IsSuccess);

        Assert.Equal("اسم جديد", field.Label);
        Assert.True(field.Required);
        Assert.Equal(["ج"], field.Options);
        Assert.False(field.Active);
        Assert.True(field.ShowInList);
        Assert.Equal(CustomFieldType.Select, field.Type);
        Assert.Equal(CustomFieldEntity.Supplier, field.Entity);
        Assert.Equal("CustomField.InvalidOptions", field.Update(Data()).Error.Code); // a list still needs its options
    }

    [Fact]
    public void Each_type_accepts_its_values_and_refuses_the_others_F5()
    {
        var text = Def(CustomFieldType.Text, "نص");
        var area = Def(CustomFieldType.Textarea, "نص طويل");
        var number = Def(CustomFieldType.Number, "رقم");
        var date = Def(CustomFieldType.Date, "تاريخ");
        var select = Def(CustomFieldType.Select, "اختيار", options: ["ST37", "ST52"]);
        var multi = Def(CustomFieldType.Multiselect, "متعدد", options: ["دهان", "غلفنة"]);
        var check = Def(CustomFieldType.Checkbox, "نعم/لا");
        var url = Def(CustomFieldType.Url, "رابط");
        FieldDefinition[] all = [text, area, number, date, select, multi, check, url];

        var saved = Save(all, Values((text, " ABC "), (area, "سطر"), (number, 12.5), (date, "2026-11-27"), (select, "ST37"), (multi, BothChoices), (check, true), (url, "https://example.com/a")));

        Assert.True(saved.IsSuccess, saved.IsFailure ? saved.Error.Description : "");
        Assert.Equal("ABC", saved.Value[CustomFieldValues.Key(text)].GetString());
        Assert.Equal(12.5m, saved.Value[CustomFieldValues.Key(number)].GetDecimal());
        Assert.True(saved.Value[CustomFieldValues.Key(check)].GetBoolean());
        Assert.Equal(2, saved.Value[CustomFieldValues.Key(multi)].GetArrayLength());

        foreach (var (field, bad) in new (FieldDefinition, object)[]
                 {
                     (text, 5), (text, new string('x', 501)), (area, new string('x', 4001)), (number, "12"), (date, "27/11/2026"), (date, "2026-13-40"),
                     (select, "ST99"), (select, 1), (multi, new[] { "دهان", "دهان" }), (multi, new[] { "غير موجود" }), (multi, "دهان"),
                     (check, "نعم"), (url, "example.com"), (url, "ftp://example.com"),
                 })
        {
            var refused = Save([field], Values((field, bad)));
            Assert.Equal("CustomField.InvalidValue", refused.Error.Code);
            Assert.Contains(field.Label, refused.Error.Description);
        }
    }

    [Fact]
    public void Null_empty_and_left_out_values_clear_the_field_F5_F7()
    {
        var text = Def(CustomFieldType.Text, "نص");
        var multi = Def(CustomFieldType.Multiselect, "متعدد", options: ["أ"]);
        var other = Def(CustomFieldType.Text, "آخر", position: 2);
        var existing = Values((text, "قديم"), (multi, OneChoice), (other, "ثابت"));

        var saved = Save([text, multi, other], Values((text, null), (multi, Array.Empty<string>())), existing);

        Assert.True(saved.IsSuccess);
        Assert.Empty(saved.Value); // `other` was left out: cleared too (F7)
    }

    [Fact]
    public void Unknown_and_deactivated_keys_are_refused_but_their_stored_values_stay_F5_F7()
    {
        var live = Def(CustomFieldType.Text, "حي");
        var hidden = Def(CustomFieldType.Text, "معطّل", active: false, position: 2);
        var existing = Values((hidden, "محفوظ"));

        Assert.Equal("CustomField.UnknownField", Save([live, hidden], Values((hidden, "جديد")), existing).Error.Code);
        Assert.Equal("CustomField.UnknownField", Save([live], new Dictionary<string, JsonElement> { ["nope"] = JsonSerializer.SerializeToElement("x") }).Error.Code);

        var saved = Save([live, hidden], Values((live, "قيمة")), existing);
        Assert.Equal("محفوظ", saved.Value[CustomFieldValues.Key(hidden)].GetString()); // the hidden field's value is kept
        Assert.Equal("قيمة", saved.Value[CustomFieldValues.Key(live)].GetString());
    }

    [Fact]
    public void Active_required_fields_need_a_value_and_inactive_ones_do_not_F6()
    {
        var a = Def(CustomFieldType.Text, "مركز التكلفة", required: true);
        var b = Def(CustomFieldType.Select, "شروط", required: true, options: ["EXW"], position: 2);
        var off = Def(CustomFieldType.Text, "معطّل", required: true, active: false, position: 3);

        var refused = Save([a, b, off], Values((a, "  ")));
        Assert.Equal("CustomField.Required", refused.Error.Code);
        Assert.Contains("مركز التكلفة", refused.Error.Description);
        Assert.Contains("شروط", refused.Error.Description);
        Assert.DoesNotContain("معطّل", refused.Error.Description);

        Assert.True(Save([a, b, off], Values((a, "CC-1"), (b, "EXW"))).IsSuccess);
        Assert.Equal(["مركز التكلفة", "شروط"], CustomFieldValues.Missing([a, b, off], CustomFieldValues.None));
        Assert.Empty(CustomFieldValues.Missing([a, b, off], Values((a, "x"), (b, "EXW"))));
    }

    [Fact]
    public void The_saved_values_do_not_depend_on_the_request_document()
    {
        var text = Def(CustomFieldType.Text, "نص");
        using var document = JsonDocument.Parse($$"""{ "{{text.Id}}": "قيمة" }""");
        var incoming = document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value);

        var saved = Save([text], incoming);
        document.Dispose();

        Assert.Equal("قيمة", saved.Value[CustomFieldValues.Key(text)].GetString());
    }
}
