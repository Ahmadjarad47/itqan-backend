using System.Globalization;
using System.Text.Json;
using Erp101.Domain.CustomFields;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 08 §6. Development only (<c>Seed:Demo</c>), after suppliers, components and cards exist: the front end's 10 field definitions and
/// the values it showed (suppliers' tax number and payment terms, the grade / approval / finish of components made of the demo steels).
/// Added only when there are no definitions.
/// </summary>
public static class CustomFieldsSeeder
{
    private static Guid FieldId(int index) => new($"01970000-0000-7000-800f-{index:x12}");

    private static readonly Guid Weight = FieldId(1);
    private static readonly Guid Grade = FieldId(2);
    private static readonly Guid Finish = FieldId(3);
    private static readonly Guid Approved = FieldId(4);
    private static readonly Guid Tax = FieldId(5);
    private static readonly Guid Terms = FieldId(6);

    private static readonly Dictionary<string, string> Grades = new()
    {
        ["ST37-10"] = "ST37",
        ["ST37-3"] = "ST37",
        ["SS304-2"] = "SS304",
        ["AL6061"] = "AL6061",
        ["C45-50"] = "C45",
    };

    private static readonly string[] Electrostatic = ["دهان إلكتروستاتيكي"];

    private static readonly string[] PaymentTerms = ["30 يوم", "نقداً", "60 يوم"];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Demo"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (await db.FieldDefinitions.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var definitions = Definitions();
        db.FieldDefinitions.AddRange(definitions);
        await SetSupplierValuesAsync(db, definitions, cancellationToken);
        await SetComponentValuesAsync(db, definitions, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static List<FieldDefinition> Definitions()
    {
        var position = new Dictionary<CustomFieldEntity, int>();
        FieldDefinition Make(int index, CustomFieldEntity entity, string label, CustomFieldType type, bool required = false, string[]? options = null, string placeholder = "", string unit = "", bool showInList = false)
        {
            position[entity] = position.GetValueOrDefault(entity) + 1;
            return FieldDefinition.Create(entity, type, new FieldDefinitionData(label, required, options ?? [], placeholder, unit, true, showInList), position[entity], FieldId(index)).Value;
        }

        return
        [
            Make(1, CustomFieldEntity.BomNode, "الوزن التقديري", CustomFieldType.Number, unit: "كغ"),
            Make(2, CustomFieldEntity.BomNode, "مادة الصنع", CustomFieldType.Select, options: ["ST37", "ST52", "SS304", "SS316", "AL6061", "C45", "أخرى"]),
            Make(3, CustomFieldEntity.BomNode, "المعالجة السطحية", CustomFieldType.Multiselect, options: ["دهان إلكتروستاتيكي", "غلفنة", "أنودة", "تلميع", "كروم"]),
            Make(4, CustomFieldEntity.BomNode, "الرسم معتمد هندسياً", CustomFieldType.Checkbox),
            Make(5, CustomFieldEntity.Supplier, "الرقم الضريبي", CustomFieldType.Text, placeholder: "مثال: 123456789", showInList: true),
            Make(6, CustomFieldEntity.Supplier, "شروط الدفع", CustomFieldType.Select, options: ["نقداً", "30 يوم", "60 يوم", "دفعة مقدمة 50%"], showInList: true),
            Make(7, CustomFieldEntity.Purchase, "مركز التكلفة", CustomFieldType.Text, required: true),
            Make(8, CustomFieldEntity.Purchase, "شروط التسليم", CustomFieldType.Select, options: ["EXW", "FOB", "CIF", "DAP", "تسليم المصنع"]),
            Make(9, CustomFieldEntity.Material, "موقع الرف", CustomFieldType.Text, placeholder: "A-01-03", showInList: true),
            Make(10, CustomFieldEntity.Operation, "أدوات خاصة مطلوبة", CustomFieldType.Textarea),
        ];
    }

    private static async Task SetSupplierValuesAsync(ApplicationDbContext db, List<FieldDefinition> definitions, CancellationToken cancellationToken)
    {
        var suppliers = await db.Suppliers.OrderBy(s => s.Id).ToListAsync(cancellationToken);
        var fields = definitions.Where(d => d.Entity == CustomFieldEntity.Supplier).ToList();
        for (var i = 0; i < suppliers.Count; i++)
        {
            var values = new Dictionary<string, JsonElement>
            {
                [Tax.ToString()] = JsonSerializer.SerializeToElement((400100200 + (i * 1371)).ToString(CultureInfo.InvariantCulture)),
                [Terms.ToString()] = JsonSerializer.SerializeToElement(PaymentTerms[i % PaymentTerms.Length]),
            };
            Apply(suppliers[i], fields, values);
        }
    }

    private static async Task SetComponentValuesAsync(ApplicationDbContext db, List<FieldDefinition> definitions, CancellationToken cancellationToken)
    {
        var codes = await db.Materials.AsNoTracking().ToDictionaryAsync(m => m.Id, m => m.Code, cancellationToken);
        var nodes = await db.BomNodes.Include(n => n.Materials).ToListAsync(cancellationToken);
        var fields = definitions.Where(d => d.Entity == CustomFieldEntity.BomNode).ToList();
        foreach (var node in nodes)
        {
            var grade = node.Materials.Select(m => codes.GetValueOrDefault(m.MaterialId)).Select(c => c is not null && Grades.TryGetValue(c, out var g) ? g : null).FirstOrDefault(g => g is not null);
            if (grade is null)
            {
                continue;
            }

            var values = new Dictionary<string, JsonElement>
            {
                [Grade.ToString()] = JsonSerializer.SerializeToElement(grade),
                [Approved.ToString()] = JsonSerializer.SerializeToElement(true),
            };
            if (grade == "ST37")
            {
                values[Finish.ToString()] = JsonSerializer.SerializeToElement(Electrostatic);
            }

            Apply(node, fields, values);
        }
    }

    /// <summary>Saves through the same rules the API uses, so the seed can't produce values the API would refuse.</summary>
    private static void Apply(ICustomizable record, List<FieldDefinition> fields, Dictionary<string, JsonElement> values)
    {
        var saved = CustomFieldValues.Save(fields, CustomFieldValues.None, values);
        if (saved.IsSuccess)
        {
            record.SetCustomFields(saved.Value);
        }
    }
}
