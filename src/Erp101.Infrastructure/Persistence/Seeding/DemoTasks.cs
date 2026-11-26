using Erp101.Domain.Tasks;
using static Erp101.Domain.Tasks.WorkTaskStatus;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>The front end's demo tasks (<c>tasks.seed.ts</c>), by component code and operation sequence.</summary>
internal static class DemoTasks
{
    /// <summary>(component code, operation sequence, department key, assignee login, start offset in days, length in days, status, target, progress quantities, archived, seen, notes, chat).</summary>
    public sealed record Spec(
        string Code,
        int Sequence,
        string Department,
        string Assignee,
        int Start,
        int Days,
        WorkTaskStatus Status,
        decimal Target,
        decimal[]? Progress = null,
        bool Archived = false,
        bool Seen = true,
        string Notes = "",
        (string Author, string Text)[]? Chat = null);

    public static readonly Spec[] Operations =
    [
        new("ATL-1.1", 20, "d-welding", "e-3", -9, 6, Active, 3, [1, 1], Notes: "الالتزام بمعيار نعومة السطح قبل الدهان",
            Chat: [("u-pm", "خالد، هل وصلت ألواح الصاج المطلوبة للقاعدة؟"), ("e-3", "نعم وصلت صباح اليوم، بدأت باللحام النقطي."), ("u-pm", "ممتاز، أبلغني عند جاهزية القطعة الثالثة للفحص.")]),
        new("ATL-2.1", 30, "d-welding", "e-4", -10, 9, Active, 3, [1], Notes: "استخدام الحماية الخلفية بغاز الأرغون"),
        new("ATL-1.2", 20, "d-bending", "e-2", -8, 6, Accepted, 12),
        new("ATL-2.2.2", 10, "d-machining", "e-5", -4, 6, Sent, 3, Seen: false, Notes: "يرجى مراجعة ملف STEP المرفق بالمكون"),
        new("ATL-1.1", 10, "d-welding", "e-3", -16, 6, Completed, 3, [1, 1, 1]),
        new("ATL-1.1.2", 10, "d-laser", "e-1", -22, 1, Completed, 18, [18], Archived: true),
        new("ATL-3.5", 10, "d-assembly", "e-6", -3, 3, Rejected, 3),
        new("HP-1.1", 20, "d-machining", "e-5", -5, 7, Active, 10, [2, 1]),
        new("HP-1.2", 20, "d-welding", "e-3", -2, 6, Sent, 5, Seen: false),
        new("ATL-5", 10, "d-electrical", "e-9", -6, 14, Active, 1),
    ];

    /// <summary>Department keys of the front end → the key digit of the people seed's department ids.</summary>
    public static readonly Dictionary<string, string> Departments = new()
    {
        ["d-laser"] = "1",
        ["d-bending"] = "2",
        ["d-welding"] = "3",
        ["d-machining"] = "4",
        ["d-assembly"] = "5",
        ["d-electrical"] = "6",
        ["d-procurement"] = "a",
    };

    /// <summary>Employee logins of the front end → the key of the people seed's employee ids.</summary>
    public static readonly Dictionary<string, string> Employees = new()
    {
        ["u-pm"] = "02",
        ["u-buyer"] = "04",
        ["e-1"] = "06",
        ["e-2"] = "07",
        ["e-3"] = "08",
        ["e-4"] = "09",
        ["e-5"] = "10",
        ["e-6"] = "11",
        ["e-7"] = "12",
        ["e-8"] = "13",
        ["e-9"] = "14",
    };

    public const string ReturnedNote = "العملية من اختصاص قسم الكهرباء";

    /// <summary>The purchase follow-up: ATL-3.3's request, RFQ stage.</summary>
    public const string PurchaseComponent = "ATL-3.3";

    public const string PurchaseDescription = "التواصل مع ثلاثة موردين على الأقل لتسعير طقم القواطع";

    public static readonly (string Author, string Text)[] PurchaseChat =
    [
        ("u-pm", "يرجى التركيز على الموردين المعتمدين لدينا أولاً."),
        ("u-buyer", "تم التواصل مع موردين اثنين، بانتظار الثالث."),
    ];

    public const string CustomTitle = "جرد أدوات ورشة اللحام";

    public const string CustomDescription = "جرد جميع أدوات ومعدات ورشة اللحام وتحديث سجل الصيانة الدورية للماكينات.";
}
