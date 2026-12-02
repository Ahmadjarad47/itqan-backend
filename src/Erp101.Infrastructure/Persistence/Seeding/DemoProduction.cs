using static Erp101.Domain.Production.QcStatus;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// The front end's workstations (<c>catalog.seed.ts</c>) and routes (<c>production.seed.ts</c>).
/// Raw material inputs and consumables are left out until part 05.
/// </summary>
internal static class DemoProduction
{
    /// <summary>(key, code, name, hourly rate, department key in PeopleSeeder).</summary>
    public static readonly (string Key, string Code, string Name, decimal Rate, string Department)[] Workstations =
    [
        ("saw", "WS-SAW-01", "منشار شريطي آلي", 18, "1"),
        ("laser", "WS-LZR-01", "ليزر فايبر 6 كيلوواط", 45, "1"),
        ("press", "WS-ABK-01", "مكبس ثني Abkant 160 طن", 30, "2"),
        ("mig", "WS-MIG-01", "محطة لحام غازي MIG", 25, "3"),
        ("tig", "WS-TIG-01", "محطة لحام TIG", 28, "3"),
        ("grind", "WS-GRD-01", "محطة تجليخ وصنفرة", 15, "3"),
        ("lathe", "WS-CNC-01", "مخرطة CNC", 40, "4"),
        ("mill", "WS-MIL-01", "فريزة CNC خماسية المحاور", 55, "4"),
        ("assembly", "WS-ASM-01", "خط التجميع الميكانيكي", 20, "5"),
        ("panel", "WS-ELC-01", "منصة تجميع اللوحات الكهربائية", 22, "6"),
        ("qc", "WS-QC-01", "مختبر الجودة والقياس", 30, "7"),
    ];

    /// <summary>(code, name): the production lines of the demo.</summary>
    public static readonly (string Code, string Name)[] Lines =
    [
        ("LINE-HEAVY", "خط التجميع الثقيل"),
        ("LINE-FINE", "خط التجميع الدقيق"),
    ];

    private const string Paint = "شركة الأمل للدهانات الصناعية";
    private const string Turning = "ورشة الدقة للخراطة";

    /// <summary>Routes by component code; sequences are 10, 20, 30… in list order.</summary>
    public static readonly (string Node, DemoOperation[] Operations)[] Routes =
    [
        ("ATL-1.1.1",
        [
            new("قص البروفيل على الطول", "saw", 4, -22, 1, "done", 15, 6, Qc: Passed),
            new("تشطيب الحواف وإزالة الرايش", "grind", 3, -21, 1, "done", 5, 4, Qc: Passed),
        ]),
        ("ATL-1.1.2",
        [
            new("القص بالليزر", "laser", 3, -22, 1, "done", 20, 4, Description: "قص الصفائح وفق ملف DXF المعتمد", Qc: Passed),
            new("ثقب وتشطيب الفتحات", "mill", 5, -20, 2, "done", 30, 6, Qc: Passed),
        ]),
        ("ATL-1.1",
        [
            new("تجميع ولحام غازي MIG", "mig", 24, -16, 6, "done", 30, 90, Components: [("ATL-1.1.1", 4), ("ATL-1.1.2", 6)],
                Description: "تثبيت البروفيلات على قالب التجميع ثم لحام نقطي ولحام نهائي", Qc: Passed),
            new("تجليخ وصنفرة خطوط اللحام", "grind", 10, -9, 6, "active", 10, 45, 60, Delay: "تأخر توريد أقراص الرفراف"),
            new("دهان إلكتروستاتيكي", null, 8, -2, 5, External: (Paint, 45), Description: "لون RAL 7035 مع طبقة أساس إيبوكسي"),
            new("فحص الأبعاد والاستوائية", "qc", 3, 4, 1, Setup: 10, Run: 30),
        ]),
        ("ATL-1.2",
        [
            new("القص بالليزر", "laser", 4, -14, 2, "done", 20, 8, Qc: Passed),
            new("ثني الصفائح (Abkant)", "press", 6, -8, 6, "late", 25, 8, 70, Delay: "صيانة طارئة للمكبس"),
            new("دهان إلكتروستاتيكي", null, 6, 0, 4, External: (Paint, 18)),
        ]),
        ("ATL-1",
        [
            new("تجميع الهيكل الرئيسي", "assembly", 14, 6, 4, Setup: 20, Run: 120, Components: [("ATL-1.1", 1), ("ATL-1.2", 4), ("ATL-1.3", 1)]),
        ]),
        ("ATL-2.1",
        [
            new("القص بالليزر", "laser", 4, -18, 1, "done", 20, 12, Qc: Passed),
            new("درفلة وثني الجدران", "press", 6, -16, 3, "done", 30, 25, Qc: Passed),
            new("لحام TIG صحي", "tig", 16, -10, 9, "active", 45, 240, 40, Description: "لحام بغاز أرغون نقي مع حماية خلفية"),
            new("تلميع داخلي Ra≤0.8", "grind", 8, 0, 4, Setup: 15, Run: 90),
            new("اختبار الضغط والتسرب", "qc", 4, 5, 1, Setup: 20, Run: 60),
        ]),
        ("ATL-2.2.2",
        [
            new("تفريز CNC", "mill", 6, -4, 6, "active", 40, 55, 50),
            new("أنودة الألمنيوم", null, 2, 3, 3, External: (Turning, 12)),
        ]),
        ("ATL-2.2",
        [
            new("تجميع مجموعة الفوهات", "assembly", 6, 7, 2, Setup: 15, Run: 60, Components: [("ATL-2.2.1", 6), ("ATL-2.2.2", 1), ("ATL-2.2.3", 6)]),
        ]),
        ("ATL-2",
        [
            new("تجميع وحدة التعبئة", "assembly", 16, 10, 5, Setup: 20, Run: 180,
                Components: [("ATL-2.1", 1), ("ATL-2.2", 1), ("ATL-2.3", 1), ("ATL-2.4", 2)]),
        ]),
        ("ATL-3.5",
        [
            new("قص وتجهيز الكابلات", "panel", 5, -3, 3, "active", 10, 60, 30),
        ]),
        ("ATL-3",
        [
            new("تجميع اللوحة الكهربائية", "panel", 24, 3, 6, Setup: 20, Run: 360),
            new("اختبار العزل والتشغيل", "qc", 4, 10, 1, Setup: 15, Run: 60),
            new("برمجة PLC وشاشة HMI", null, 16, 5, 5, Company: ("9", 22), Description: "تطوير برنامج التحكم وواجهة التشغيل في قسم الهندسة"),
        ]),
        ("ATL-4",
        [
            new("تجميع النظام الهوائي", "assembly", 10, 8, 3, Setup: 15, Run: 120),
        ]),
        ("ATL-5",
        [
            new("برمجة PLC وواجهة HMI", "panel", 40, -6, 14, "active", 0, 1800, 35),
            new("اختبار المحاكاة", "qc", 8, 9, 2, Run: 240),
        ]),
        ("ATL-200",
        [
            new("التجميع النهائي للخط", "assembly", 32, 16, 8, Setup: 60, Run: 480,
                Components: [("ATL-1", 1), ("ATL-2", 1), ("ATL-3", 1), ("ATL-4", 1), ("ATL-5", 1)]),
            new("اختبار القبول في المصنع FAT", "qc", 12, 25, 3, Setup: 30, Run: 240),
        ]),
        ("HP-1.1",
        [
            new("القص بالليزر", "laser", 6, -8, 2, "done", 25, 30, Qc: Passed),
            new("تشغيل سطوح الارتكاز", "mill", 14, -5, 7, "active", 60, 120, 25),
        ]),
        ("HP-1.2",
        [
            new("القص بالليزر", "laser", 5, -6, 2, "done", 25, 35, Description: "رُفضت دفعة بسبب انحراف في الأبعاد", Qc: Rejected),
            new("لحام الأضلاع التقوية", "mig", 16, -2, 6, "active", 30, 150, 10),
        ]),
        ("HP-1.3.1",
        [
            new("تفريز سطح الطاولة", "mill", 18, 2, 5, Setup: 45, Run: 180),
        ]),
        ("HP-2.1",
        [
            new("خراطة القميص الداخلية", null, 12, -3, 10, "active", Progress: 45, External: (Turning, 210), Description: "خراطة وتنعيم Honing بدقة H8"),
        ]),
        ("HP-3.3",
        [
            new("قص وثني ولحام الخزان", "mig", 10, 4, 4, Setup: 30, Run: 120),
        ]),
        ("HP-1",
        [
            new("تجميع هيكل المكبس", "assembly", 20, 14, 5, Setup: 40, Run: 240, Components: [("HP-1.1", 2), ("HP-1.2", 1), ("HP-1.3", 1)]),
        ]),
    ];
}
