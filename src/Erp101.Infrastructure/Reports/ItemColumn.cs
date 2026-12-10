using ClosedXML.Excel;
using Erp101.Application.Abstractions.Reports;

namespace Erp101.Infrastructure.Reports;

/// <summary>One column of the item table of a branch sheet: its group, header, width, number format and the value it shows.</summary>
internal sealed record ItemColumn(string Group, string Header, double Width, string? Format, Func<BranchReportItem, XLCellValue> Value)
{
    public const string Number = "#,##0.00";
    public const string Count = "0";
    public const string Percent = "0.0%";
    public const string Date = "yyyy-mm-dd";

    public const string DataGroup = "بيانات الصنف";
    public const string ProgressGroup = "الإنجاز";
    public const string MakeGroup = "التصنيع";
    public const string BuyGroup = "الشراء";
    public const string TaskGroup = "المهام";
    public const string CostGroup = "الكلفة";

    public static IReadOnlyList<ItemColumn> For(bool includeCost)
    {
        List<ItemColumn> columns =
        [
            new(DataGroup, "الرمز", 14, null, i => i.Code),
            new(DataGroup, "الاسم", 36, null, i => ReportLook.Indented(i.Name, i.Level)),
            new(DataGroup, "المستوى", 8, Count, i => i.Level),
            new(DataGroup, "القرار", 11, null, i => ReportLook.Decision(i.Decision)),
            new(DataGroup, "المسؤول", 18, null, i => i.OwnerName ?? string.Empty),
            new(DataGroup, "الكمية لكل أب", 11, Number, i => i.Quantity),
            new(DataGroup, "الوحدة", 9, null, i => ReportLook.Unit(i.Unit)),
            new(DataGroup, "الكمية الإجمالية", 12, Number, i => i.TotalQuantity),
            new(ProgressGroup, "الإنجاز", 14, Percent, i => i.Progress / 100m),
            new(ProgressGroup, "الحالة", 13, null, i => ReportLook.Status(i.Status)),
            new(MakeGroup, "العمليات", 9, Count, i => Op(i, o => o.Total)),
            new(MakeGroup, "منجزة", 8, Count, i => Op(i, o => o.Done)),
            new(MakeGroup, "قيد التنفيذ", 10, Count, i => Op(i, o => o.InProgress)),
            new(MakeGroup, "لم تبدأ", 8, Count, i => Op(i, o => o.NotStarted)),
            new(MakeGroup, "ساعات مخططة", 11, Number, i => Op(i, o => o.PlannedHours)),
            new(MakeGroup, "ساعات منجزة", 11, Number, i => Op(i, o => o.DoneHours)),
            new(MakeGroup, "ساعات متبقية", 11, Number, i => Op(i, o => o.RemainingHours)),
            new(BuyGroup, "رقم الطلب", 14, null, i => i.Purchase?.Number ?? string.Empty),
            new(BuyGroup, "المرحلة الحالية", 26, null, i => i.Purchase?.Stage ?? string.Empty),
            new(BuyGroup, "المراحل المنجزة", 11, null, i => i.Purchase is { } p ? $"{p.StagesDone}/{p.StageCount}" : string.Empty),
            new(BuyGroup, "المورّد", 22, null, i => i.Purchase?.Suppliers ?? string.Empty),
            new(BuyGroup, "الوصول المتوقع", 13, Date, i => i.Purchase?.Eta is { } eta ? eta.ToDateTime(TimeOnly.MinValue) : Blank.Value),
            new(BuyGroup, "مستلم", 8, null, i => i.Purchase is { } p ? ReportLook.YesNo(p.Received) : string.Empty),
            new(TaskGroup, "المهام", 8, Count, i => i.Tasks.Total),
            new(TaskGroup, "منجزة", 8, Count, i => i.Tasks.Done),
            new(TaskGroup, "مفتوحة", 8, Count, i => i.Tasks.Open),
            new(TaskGroup, "متأخرة", 8, Count, i => i.Tasks.Late),
        ];

        if (includeCost)
        {
            columns.AddRange(
            [
                new(CostGroup, "كلفة الوحدة", 13, Number, i => Money(i, c => c.UnitCost)),
                new(CostGroup, "الكلفة الإجمالية", 14, Number, i => Money(i, c => c.Total)),
                new(CostGroup, "المنفَّذ (تقدير بالإنجاز)", 15, Number, i => Money(i, c => c.Executed)),
                new(CostGroup, "المتبقي", 13, Number, i => Money(i, c => c.Remaining)),
            ]);
        }

        return columns;
    }

    private static XLCellValue Op(BranchReportItem item, Func<BranchReportOperations, decimal> pick) =>
        item.Operations is { } ops ? pick(ops) : Blank.Value;

    private static XLCellValue Money(BranchReportItem item, Func<BranchReportCost, decimal> pick) =>
        item.Cost is { } cost ? pick(cost) : Blank.Value;
}
