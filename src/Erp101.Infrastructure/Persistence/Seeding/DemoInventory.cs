using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using static Erp101.Domain.Bom.UnitOfMeasure;
using static Erp101.Domain.Inventory.CostMethod;
using static Erp101.Domain.Inventory.MaterialKind;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>The front end's warehouses, dropdown lists and product cards (<c>warehouse.seed.ts</c>, <c>catalog.seed.ts</c>).</summary>
internal static class DemoInventory
{
    /// <summary>(key, code, name, address, phones, parent key, shelf prefix, shelf count).</summary>
    public static readonly (string Key, string Code, string Name, string Address, string Phones, string? Parent, string Prefix, int Shelves)[] Warehouses =
    [
        ("main", "WH-MAIN", "المستودع الرئيسي", "المنطقة الصناعية بعدرا - البوابة 2", "+963 11 555 0200", null, "A", 4),
        ("metals", "WH-MET", "مستودع المعادن", "المستودع الرئيسي - الجناح الشرقي", "+963 11 555 0201", "main", "MET", 6),
        ("consumables", "WH-CON", "مستودع المستهلكات", "المستودع الرئيسي - الجناح الغربي", "+963 11 555 0202", "main", "CON", 4),
        ("purchased", "WH-PRC", "مستودع الأجزاء المشتراة", "المستودع الرئيسي - منطقة الاستلام", "+963 11 555 0203", "main", "PRC", 3),
        ("electrical", "WH-ELC", "مستودع الكهرباء", "مبنى الأتمتة - الطابق الأرضي", "+963 11 555 0210", null, "ELC", 3),
        ("hydraulic", "WH-HYD", "مستودع الهيدروليك", "مبنى الأتمتة - الملحق الخلفي", "+963 11 555 0211", "electrical", "HYD", 2),
    ];

    /// <summary>(key, list, name, code).</summary>
    public static readonly (string Key, CatalogList List, string Name, string Code)[] Options =
    [
        ("tools", CatalogList.Category, "أدوات", "TLS"),
        ("raw", CatalogList.Category, "مواد أولية", "RAW"),
        ("semi", CatalogList.Category, "مواد نصف مصنعة", "SEM"),
        ("supplies", CatalogList.Category, "مستلزمات", "SUP"),
        ("purchased", CatalogList.Category, "قطع مشتراة", "PRC"),
        ("mech", CatalogList.Nature, "ميكانيكية", "MEC"),
        ("elec", CatalogList.Nature, "كهربائية", "ELC"),
        ("admin", CatalogList.Nature, "إدارية", "ADM"),
        ("chem", CatalogList.Nature, "كيميائية", "CHM"),
        ("hyd", CatalogList.Nature, "هيدروليكية", "HYD"),
    ];

    /// <summary>
    /// One card. <see cref="DemoCard.Locations"/> are (warehouse key, shelf number, quantity on hand today). An idle card has
    /// no issues (stagnant); <see cref="DemoCard.Expiry"/> gives the two batches' expiry in days from today.
    /// </summary>
    public static readonly DemoCard[] Cards =
    [
        new("ST37-10", "صاج فولاذي ST37 سماكة 10 مم", Raw, Kg, 1.1m, 800, 4000, "raw", "mech", Fifo, 15, [("metals", 1, 2000), ("main", 1, 400)]),
        new("ST37-3", "صاج فولاذي ST37 سماكة 3 مم", Raw, Kg, 1.15m, 500, 2500, "raw", "mech", Fifo, 15, [("metals", 2, 1350)]),
        new("SS304-2", "صاج ستانلس 304 سماكة 2 مم", Raw, Kg, 4.2m, 200, 600, "raw", "mech", Fifo, 20, [("metals", 3, 320)], Idle: true),
        new("PRF-80", "بروفيل فولاذي 80×80×4", Raw, M, 9.5m, 60, 300, "semi", "mech", Fifo, 15, [("metals", 4, 140)]),
        new("PRF-40", "بروفيل فولاذي 40×40×3", Raw, M, 4.8m, 80, 400, "semi", "mech", Fifo, 15, [("metals", 4, 160), ("main", 2, 60)]),
        new("C45-50", "قضيب مدور C45 قطر 50 مم", Raw, Kg, 1.6m, 250, 1000, "raw", "mech", Average, 12, [("metals", 5, 610)]),
        new("AL6061", "ألمنيوم 6061 مسحوب", Raw, Kg, 5.5m, 120, 300, "raw", "mech", Average, 18, [("metals", 6, 95)]),
        new("CBL-2.5", "كابل نحاسي 2.5 مم²", Raw, M, 0.9m, 300, 1500, "raw", "elec", Average, 20, [("electrical", 1, 900)]),
        new("HOSE-12", "خرطوم هيدروليكي 1/2 إنش", Raw, M, 6, 30, 120, "raw", "hyd", Average, 20, [("hydraulic", 1, 45)], Idle: true),
        new("SAND-80", "ورق صنفرة P80", Consumable, Pcs, 0.6m, 150, 800, "supplies", "mech", Average, 25, [("consumables", 1, 380)]),
        new("FLAP-125", "قرص رفراف 125 مم", Consumable, Pcs, 2.4m, 60, 200, "supplies", "mech", Average, 25, [("consumables", 1, 42)]),
        new("CUT-115", "قرص قص 115 مم", Consumable, Pcs, 1.2m, 80, 400, "tools", "mech", Average, 25, [("consumables", 2, 210)]),
        new("WIRE-08", "سلك لحام MIG قطر 0.8 مم", Consumable, Kg, 3.2m, 50, 300, "supplies", "mech", Fifo, 20, [("consumables", 3, 160)]),
        new("GAS-MIX", "غاز حماية Ar/CO₂", Consumable, L, 0.05m, 4000, 10000, "supplies", "chem", Average, 10, [("consumables", 4, 12000)], Expiry: (-4, 200)),
        new("PAINT-01", "دهان إيبوكسي أساس", Consumable, L, 9, 40, 150, "supplies", "chem", Fifo, 22, [("consumables", 4, 75)], Expiry: (18, 160)),
    ];
}
