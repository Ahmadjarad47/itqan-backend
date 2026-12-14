using ClosedXML.Excel;
using Erp101.Application.Abstractions.Reports;
using Erp101.Domain.Bom;
using Erp101.Domain.Tasks;
using Erp101.Infrastructure.Reports;

namespace Erp101.Infrastructure.UnitTests.Reports;

public sealed class BranchReportWorkbookTests
{
    private static readonly BranchReportCost Cost = new(10m, 20m, 5m, 15m);

    private static BranchReportItem Item(string code, int level, bool cost, SourcingDecision? decision = SourcingDecision.Make) => new(
        code, $"صنف {code}", level, decision, "مسؤول", 2m, UnitOfMeasure.Pcs, 4m, 40m, BranchItemStatus.InProgress,
        new BranchReportOperations(3, 1, 1, 1, 6m, 2m, 4m),
        decision == SourcingDecision.Buy ? new BranchReportPurchaseInfo("PR-1", "طلب عروض الأسعار (RFQ)", 2, 10, "مورّد أ", new DateOnly(2027, 1, 5), false) : null,
        new BranchReportTaskCounts(2, 1, 1, 1),
        cost ? Cost : null);

    private static BranchReportTotals Totals(bool cost) => new(
        40m, 3, 0, 3, 0, 2, 1, 0, 0, 6, 2, 2, 2, 12m, 4m, 8m, 1, 0, 1, 2, 1, 1, 1, cost ? Cost : null);

    private static BranchReport Report(bool cost, params string[] childCodes)
    {
        var sections = childCodes.Select(code =>
        {
            var root = Item(code, 1, cost);
            return new BranchReportSection(code, $"فرع {code}", root, Totals(cost), [root, Item($"{code}.1", 2, cost, SourcingDecision.Buy)]);
        }).ToList();
        return new BranchReport(
            "شركة الاختبار", "P-100", "المنتج", "PRJ-1", "مشروع", 2, new DateTimeOffset(2026, 12, 9, 8, 30, 0, TimeSpan.Zero), cost, Totals(cost), sections,
            [new BranchReportRemaining("A-1", "A-1.1", "صنف", 2, SourcingDecision.Buy, null, 20m, "بانتظار مرحلة: طلب عروض الأسعار (RFQ)")],
            [new BranchReportTask("A-1", "A-1", "صنف", "T-1", "مهمة", "موظف", WorkTaskStatus.Active, new DateOnly(2026, 12, 1), true)],
            [new BranchReportPurchase("A-1", "A-1.1", "صنف", "PR-1", "طلب عروض الأسعار (RFQ)", 2, 10, "مورّد أ", null, false)]);
    }

    private static XLWorkbook Open(byte[] bytes) => new(new MemoryStream(bytes));

    [Fact]
    public void Sheets_are_summary_then_one_per_child_then_tasks_and_purchases()
    {
        using var book = Open(new BranchReportWorkbook().Write(Report(cost: true, "A-1", "B-2")));

        Assert.Equal(["الملخص العام", "A-1", "B-2", "المهام", "المشتريات"], book.Worksheets.Select(s => s.Name));
    }

    [Fact]
    public void Every_sheet_is_right_to_left_in_the_house_font_and_landscape()
    {
        using var book = Open(new BranchReportWorkbook().Write(Report(cost: true, "A-1")));

        foreach (var sheet in book.Worksheets)
        {
            Assert.True(sheet.RightToLeft, sheet.Name);
            Assert.Equal("IBM Plex Sans Arabic", sheet.Style.Font.FontName);
            Assert.Equal(XLPageOrientation.Landscape, sheet.PageSetup.PageOrientation);
            Assert.Equal(1, sheet.PageSetup.PagesWide);
        }
    }

    [Fact]
    public void Cost_columns_and_cards_exist_only_when_the_report_includes_cost()
    {
        using var withCost = Open(new BranchReportWorkbook().Write(Report(cost: true, "A-1")));
        using var without = Open(new BranchReportWorkbook().Write(Report(cost: false, "A-1")));

        Assert.Contains(Texts(withCost), t => t.Contains("الكلفة"));
        Assert.DoesNotContain(Texts(without), t => t.Contains("الكلفة") || t.Contains("المنفَّذ") || t.Contains("كلفة"));
        Assert.True(withCost.Worksheet("A-1").LastColumnUsed()!.ColumnNumber() > without.Worksheet("A-1").LastColumnUsed()!.ColumnNumber());
    }

    [Fact]
    public void Each_direct_child_code_in_the_summary_links_to_its_sheet()
    {
        using var book = Open(new BranchReportWorkbook().Write(Report(cost: false, "A-1", "B-2")));
        var summary = book.Worksheet("الملخص العام");

        foreach (var code in new[] { "A-1", "B-2" })
        {
            var cell = summary.CellsUsed().First(c => c.Address.ColumnNumber == 1 && c.GetString() == code && c.HasHyperlink);
            var link = cell.GetHyperlink();
            Assert.False(link.IsExternal);
            Assert.Contains(code, link.InternalAddress);
        }
    }

    [Fact]
    public void A_child_sheet_lists_every_item_has_a_filter_and_frozen_header()
    {
        using var book = Open(new BranchReportWorkbook().Write(Report(cost: false, "A-1")));
        var sheet = book.Worksheet("A-1");

        Assert.Contains(sheet.CellsUsed(), c => c.GetString() == "A-1.1" && c.Address.ColumnNumber == 1);
        Assert.True(sheet.AutoFilter.IsEnabled);
        Assert.True(sheet.SheetView.SplitRow > 0);
        Assert.True(sheet.ConditionalFormats.Any());
    }

    [Fact]
    public void Sheet_names_drop_forbidden_characters_stay_within_31_and_are_unique()
    {
        using var book = Open(new BranchReportWorkbook().Write(Report(cost: false, "A/B:[1]?", "AB1", new string('x', 40), "المهام")));

        var names = book.Worksheets.Select(s => s.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(names, n => Assert.True(n.Length <= 31 && n.IndexOfAny(['[', ']', ':', '*', '?', '/', '\\']) < 0, n));
    }

    private static IEnumerable<string> Texts(XLWorkbook book) =>
        book.Worksheets.SelectMany(s => s.CellsUsed()).Select(c => c.GetString());
}
