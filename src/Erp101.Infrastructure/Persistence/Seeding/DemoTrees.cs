using Erp101.Domain.Bom;
using static Erp101.Domain.Bom.Discipline;
using static Erp101.Domain.Bom.SourcingDecision;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>The product trees of the front end's demo projects (<c>infrastructure/seed/projects.seed.ts</c>).</summary>
internal static class DemoTrees
{
    public static readonly (Guid ProjectId, string Prefix, DemoNode Root)[] All =
    [
        (new Guid("01970000-0000-7000-8005-000000000001"), "ATL", Atl()),
        (new Guid("01970000-0000-7000-8005-000000000002"), "HP", Hp()),
        (new Guid("01970000-0000-7000-8005-000000000003"), "CV", Cv()),
    ];

    private static DemoNode Atl() => new(
        "خط تعبئة آلي للسوائل ATL-200",
        Decision: Make,
        Description: "خط تعبئة نصف آلي بست فوهات بطاقة 1200 عبوة في الساعة مع لوحة تحكم PLC.")
    {
        Children =
        [
            new("الهيكل الرئيسي", Decision: Make)
            {
                Children =
                [
                    new("قاعدة الهيكل الملحومة", Decision: Make)
                    {
                        Children =
                        [
                            new("بروفيل القاعدة 80×80", Quantity: 4, Decision: Make),
                            new("صفيحة تثبيت 10 مم", Quantity: 6, Decision: Make),
                            new("رجل تسوية قابلة للتعديل M20", Quantity: 6, Decision: Buy, Price: 14),
                        ],
                    },
                    new("ألواح التغطية الجانبية", Quantity: 4, Decision: Make),
                    new("طقم عناصر الربط والتثبيت", Unit: UnitOfMeasure.Set, Decision: Buy, Price: 65),
                ],
            },
            new("وحدة التعبئة", Decision: Make)
            {
                Children =
                [
                    new("خزان التعبئة الستانلس 200 لتر", Decision: Make),
                    new("مجموعة فوهات التعبئة", Decision: Make)
                    {
                        Children =
                        [
                            new("فوهة تعبئة ستانلس", Quantity: 6, Decision: Buy, Price: 85),
                            new("حامل الفوهات", Decision: Make),
                            new("صمام إغلاق بالتحكم الهوائي", Pneumatic, Quantity: 6, Decision: Buy, Price: 120),
                        ],
                    },
                    new("مضخة طرد مركزي صحية", Decision: Buy, Price: 1450),
                    new("حساس مستوى سعوي", Electronic, Quantity: 2, Decision: Buy, Price: 210),
                ],
            },
            new("لوحة التحكم الكهربائية", Electrical, Decision: Make)
            {
                Children =
                [
                    new("خزانة كهربائية IP65", Electrical, Decision: Buy, Price: 380),
                    new("وحدة تحكم منطقية PLC", Electronic, Decision: Buy, Price: 1250),
                    new("شاشة تشغيل HMI لمسية 7 إنش", Electronic, Decision: Buy, Price: 640),
                    new("طقم القواطع والمرحلات", Electrical, Unit: UnitOfMeasure.Set, Decision: Buy, Price: 290),
                    new("كابلات التمديد الداخلي", Electrical, Decision: Make),
                ],
            },
            new("النظام الهوائي", Pneumatic, Decision: Make)
            {
                Children =
                [
                    new("اسطوانة هوائية Ø50", Pneumatic, Quantity: 4, Decision: Buy, Price: 95),
                    new("وحدة معالجة الهواء FRL", Pneumatic, Decision: Buy, Price: 160),
                    new("مجموعة الصمامات الكهروهوائية", Pneumatic, Unit: UnitOfMeasure.Set, Decision: Buy, Price: 420),
                ],
            },
            new("برنامج التحكم والتشغيل", Software, Decision: Make),
        ],
    };

    private static DemoNode Hp() => new(
        "مكبس هيدروليكي 50 طن HP-50",
        Decision: Make,
        Description: "مكبس هيدروليكي رباعي الأعمدة بقوة 50 طن مع ستارة أمان ضوئية.")
    {
        Children =
        [
            new("هيكل المكبس", Decision: Make)
            {
                Children =
                [
                    new("العمود الجانبي", Quantity: 2, Decision: Make),
                    new("الجسر العلوي", Decision: Make),
                    new("طاولة العمل", Decision: Make)
                    {
                        Children =
                        [
                            new("صفيحة الطاولة المشغولة", Decision: Make),
                            new("مجرى تثبيت T", Quantity: 4, Decision: Make),
                        ],
                    },
                ],
            },
            new("الاسطوانة الهيدروليكية الرئيسية", Hydraulic, Decision: Make)
            {
                Children =
                [
                    new("قميص الاسطوانة", Hydraulic, Decision: Make),
                    new("ذراع المكبس المكروم", Hydraulic, Decision: Buy, Price: 680),
                    new("طقم موانع التسرب", Hydraulic, Unit: UnitOfMeasure.Set, Decision: Buy, Price: 140),
                ],
            },
            new("وحدة القدرة الهيدروليكية", Hydraulic, Decision: Make)
            {
                Children =
                [
                    new("مضخة مسننات 20 ل/د", Hydraulic, Decision: Buy, Price: 890),
                    new("محرك كهربائي 7.5 كيلوواط", Electrical, Decision: Buy, Price: 720),
                    new("خزان الزيت 100 لتر", Decision: Make),
                    new("خراطيم وتوصيلات", Hydraulic, Unit: UnitOfMeasure.Set, Decision: Make),
                ],
            },
            new("لوحة التحكم والأمان", Electrical, Decision: Make)
            {
                Children =
                [
                    new("ستارة ضوئية للأمان", Electronic, Decision: Buy, Price: 950),
                    new("وحدة تحكم PLC مدمجة", Electronic, Decision: Buy, Price: 540),
                ],
            },
        ],
    };

    private static DemoNode Cv() => new(
        "ناقل سيور معياري CV-12",
        Decision: Make,
        Description: "ناقل سيور بطول 12 متر بإطار ألمنيوم معياري وسرعة متغيرة.")
    {
        Children =
        [
            new("الإطار المعياري", Decision: Make)
            {
                Children =
                [
                    new("بروفيل الإطار الألمنيوم", Quantity: 4, Decision: Make),
                    new("رجل الدعم", Quantity: 6, Decision: Make),
                ],
            },
            new("مجموعة الدرافيل", Decision: Make)
            {
                Children =
                [
                    new("درفيل القيادة", Decision: Make),
                    new("درفيل الشد"),
                    new("محمل كروي UCP", Quantity: 8, Decision: Buy, Price: 35),
                ],
            },
            new("السير الناقل PVC", Decision: Buy, Price: 610),
            new("وحدة الإدارة", Electrical)
            {
                Children =
                [
                    new("محرك مع علبة تخفيض", Electrical),
                    new("مغير سرعة VFD", Electronic),
                ],
            },
        ],
    };
}
