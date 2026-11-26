using Erp101.Domain.Procurement;
using static Erp101.Domain.Procurement.PurchasePriority;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>The front end's suppliers and purchase requests (<c>catalog.seed.ts</c>, <c>procurement.seed.ts</c>).</summary>
internal static class DemoProcurement
{
    /// <summary>(key, name, category, rating, contact person, phone, email, city).</summary>
    public static readonly (string Key, string Name, string Category, int Rating, string Person, string Phone, string Email, string City)[] Suppliers =
    [
        ("s-1", "شركة دمشق للمعادن", "معادن وصاج", 4, "م. باسل عيسى", "+963 11 555 0101", "sales@damascus-metals.example", "دمشق"),
        ("s-2", "مؤسسة حلب للتجهيزات الكهربائية", "مكونات كهربائية", 5, "ماهر زيدان", "+963 21 555 0144", "info@aleppo-electric.example", "حلب"),
        ("s-3", "الشركة المتحدة للأتمتة الصناعية", "إلكترونيات وأتمتة", 4, "م. لينا حمدان", "+963 11 555 0177", "contact@united-automation.example", "دمشق"),
        ("s-4", "مؤسسة الساحل للأنظمة الهوائية", "أنظمة هوائية", 3, "جورج خوري", "+963 41 555 0123", "orders@sahel-pneumatics.example", "اللاذقية"),
        ("s-5", "الشركة الوطنية للهيدروليك", "أنظمة هيدروليكية", 4, "م. فادي سليمان", "+963 31 555 0190", "sales@national-hydraulics.example", "حمص"),
        ("s-6", "مستودعات البراغي الحديثة", "عناصر ربط وتثبيت", 3, "نزار الحمصي", "+963 33 555 0112", "info@modern-fasteners.example", "حماة"),
        ("s-7", "شركة الأمل للدهانات الصناعية", "دهانات ومعالجة سطوح", 4, "سامي العمر", "+963 11 555 0165", "service@amal-coatings.example", "ريف دمشق"),
        ("s-8", "ورشة الدقة للخراطة", "خدمات تصنيع خارجية", 5, "أبو محمد الدقاق", "+963 21 555 0138", "workshop@precision-turning.example", "حلب"),
        ("s-9", "الشرق لتقنيات التحكم", "إلكترونيات وأتمتة", 3, "م. علا يوسف", "+963 11 555 0150", "sales@east-controls.example", "دمشق"),
    ];

    /// <summary>A request at a stage: <paramref name="Done"/> stages completed, in flow order; quotes are (supplier key, unit price, lead days).</summary>
    public sealed record Spec(
        int Done,
        (string Supplier, decimal Price, int LeadDays)[]? Quotes = null,
        bool QualityFailed = false,
        int? EtaOffset = null,
        PurchasePriority Priority = Normal);

    /// <summary>Component requests, by the component's code.</summary>
    public static readonly (string Code, Spec Spec)[] Components =
    [
        ("ATL-1.1.3", new(10, [("s-6", 14, 7), ("s-1", 16, 5)])),
        ("ATL-1.3", new(8, [("s-6", 65, 6), ("s-1", 72, 4)], EtaOffset: -2)),
        ("ATL-2.2.1", new(6, [("s-8", 85, 18), ("s-1", 92, 12), ("s-4", 99, 20)], EtaOffset: 6, Priority: High)),
        ("ATL-2.2.3", new(6, [("s-4", 120, 15), ("s-3", 131, 10)], EtaOffset: -4, Priority: Urgent)),
        ("ATL-2.3", new(4, [("s-5", 1450, 30), ("s-8", 1390, 45), ("s-3", 1520, 21)], Priority: High)),
        ("ATL-2.4", new(3, [("s-3", 210, 14)])),
        ("ATL-3.1", new(9, [("s-2", 380, 10), ("s-9", 365, 14)], QualityFailed: true, EtaOffset: -6)),
        ("ATL-3.2", new(7, [("s-3", 1250, 21), ("s-9", 1190, 28)], EtaOffset: 9, Priority: High)),
        ("ATL-3.3", new(2)),
        ("ATL-3.4", new(5, [("s-2", 290, 7), ("s-9", 305, 5)])),
        ("ATL-4.1", new(1)),
        ("ATL-4.2", new(3, [("s-4", 160, 12)])),
        ("ATL-4.3", new(0)),
        ("HP-2.2", new(5, [("s-5", 680, 25), ("s-8", 640, 30)], Priority: High)),
        ("HP-2.3", new(3, [("s-5", 140, 10)])),
        ("HP-3.1", new(6, [("s-5", 890, 20), ("s-3", 940, 15)], EtaOffset: 12)),
        ("HP-3.2", new(2)),
        ("HP-4.1", new(1, Priority: Urgent)),
        ("HP-4.2", new(0)),
        ("CV-2.3", new(0)),
        ("CV-3", new(0)),
    ];

    public static readonly Spec Standalone = new(6, [("s-1", 38, 7), ("s-6", 35, 10)], EtaOffset: 3);

    public const string StandaloneTitle = "معدات وقاية شخصية لورشة اللحام";

    /// <summary>Supply requests: (title, quantity, unit, card code, warehouse code, spec).</summary>
    public static readonly (string Title, decimal Quantity, Domain.Bom.UnitOfMeasure Unit, string Card, string Warehouse, Spec Spec)[] Supply =
    [
        ("ألمنيوم 6061 مسحوب", 150, Domain.Bom.UnitOfMeasure.Kg, "AL6061", "WH-MET", new(9, [("s-1", 5.8m, 8), ("s-8", 6.1m, 6)], EtaOffset: -1, Priority: High)),
        ("قرص رفراف 125 مم", 100, Domain.Bom.UnitOfMeasure.Pcs, "FLAP-125", "WH-CON", new(3, [("s-6", 2.6m, 5)])),
    ];

    /// <summary>The warehouse that receives purchased components (the front end's "purchased parts" warehouse).</summary>
    public const string PurchasedWarehouse = "WH-PRC";

    public static readonly (int Price, int Quality, int Delivery, int Reliability)[] Scores = [(8, 8, 7, 9), (7, 7, 8, 6), (6, 9, 5, 7)];

    public static readonly ContactChannel[] Channels = [ContactChannel.Email, ContactChannel.Phone, ContactChannel.Whatsapp];

    public static readonly string[] Terms = ["30% مقدم والباقي عند التسليم", "نقداً عند الاستلام", "آجل 30 يوم"];
}
