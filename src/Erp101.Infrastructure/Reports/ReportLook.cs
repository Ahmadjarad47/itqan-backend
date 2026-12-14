using ClosedXML.Excel;
using Erp101.Application.Abstractions.Reports;
using Erp101.Domain.Bom;
using Erp101.Domain.Tasks;

namespace Erp101.Infrastructure.Reports;

/// <summary>The "Raad" visual identity and the Arabic words of the branch workbook.</summary>
internal static class ReportLook
{
    public const string Font = "IBM Plex Sans Arabic";

    public static readonly XLColor Forest = XLColor.FromHtml("#054239");
    public static readonly XLColor ForestDark = XLColor.FromHtml("#033530");
    public static readonly XLColor ForestSoft = XLColor.FromHtml("#E1EDEA");
    public static readonly XLColor Wheat = XLColor.FromHtml("#B9A779");
    public static readonly XLColor WheatSoft = XLColor.FromHtml("#EDEBE0");
    public static readonly XLColor Zebra = XLColor.FromHtml("#F7F6F1");
    public static readonly XLColor Grid = XLColor.FromHtml("#E3E0D3");
    public static readonly XLColor DataBar = XLColor.FromHtml("#2C6A5F");
    public static readonly XLColor Text = XLColor.FromHtml("#1F2D2A");

    public static (XLColor Foreground, XLColor Background) StatusColors(BranchItemStatus status) => status switch
    {
        BranchItemStatus.Done => (XLColor.FromHtml("#2F7A5C"), XLColor.FromHtml("#E2F1EA")),
        BranchItemStatus.InProgress => (XLColor.FromHtml("#A8741A"), XLColor.FromHtml("#F8EED8")),
        _ => (XLColor.FromHtml("#9B2C3A"), XLColor.FromHtml("#F4E3E5")),
    };

    public static string Status(BranchItemStatus status) => status switch
    {
        BranchItemStatus.Done => "منجز",
        BranchItemStatus.InProgress => "قيد التنفيذ",
        _ => "لم يبدأ",
    };

    public static string Decision(SourcingDecision? decision) => decision switch
    {
        SourcingDecision.Make => "تصنيع",
        SourcingDecision.Buy => "شراء",
        SourcingDecision.Assemble => "تجميع",
        _ => "غير محدد",
    };

    public static string Unit(UnitOfMeasure unit) => unit switch
    {
        UnitOfMeasure.Pcs => "قطعة",
        UnitOfMeasure.Kg => "كغ",
        UnitOfMeasure.M => "م",
        UnitOfMeasure.M2 => "م²",
        UnitOfMeasure.L => "لتر",
        UnitOfMeasure.Set => "طقم",
        UnitOfMeasure.Pack => "عبوة",
        _ => string.Empty,
    };

    public static string Task(WorkTaskStatus status) => status switch
    {
        WorkTaskStatus.Sent => "مُرسلة",
        WorkTaskStatus.Accepted => "مقبولة",
        WorkTaskStatus.Rejected => "مرفوضة",
        WorkTaskStatus.Active => "قيد التنفيذ",
        WorkTaskStatus.Completed => "منجزة",
        _ => string.Empty,
    };

    public static string YesNo(bool value) => value ? "نعم" : "لا";

    /// <summary>Two spaces and a dash per level, so the tree reads in a flat column.</summary>
    public static string Indented(string name, int level) => level <= 0 ? name : $"{new string(' ', level * 2)}— {name}";
}
