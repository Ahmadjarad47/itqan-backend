using System.Globalization;
using ClosedXML.Excel;
using Erp101.Application.Abstractions.Reports;

namespace Erp101.Infrastructure.Reports;

/// <summary>
/// Writes the branch report (spec 16) as an Arabic right-to-left workbook in the Raad identity: a summary, one sheet per direct
/// child, then all tasks and all purchases of the branch.
/// </summary>
public sealed class BranchReportWorkbook : IBranchReportWorkbook
{
    public const string SummarySheet = "الملخص العام";
    public const string TasksSheet = "المهام";
    public const string PurchasesSheet = "المشتريات";

    private const int BandRows = 3;

    public byte[] Write(BranchReport report)
    {
        using var workbook = new XLWorkbook();
        var summary = workbook.Worksheets.Add(SummarySheet);

        var taken = new HashSet<string>([SummarySheet, TasksSheet, PurchasesSheet], StringComparer.OrdinalIgnoreCase);
        var sheets = report.Sections.Select(s => (Section: s, Sheet: workbook.Worksheets.Add(SheetName(s.Code, taken)))).ToList();
        var tasks = workbook.Worksheets.Add(TasksSheet);
        var purchases = workbook.Worksheets.Add(PurchasesSheet);

        WriteSummary(summary, report, sheets);
        foreach (var (section, sheet) in sheets)
        {
            WriteSection(sheet, summary, report, section);
        }

        WriteTasks(tasks, summary, report);
        WritePurchases(purchases, summary, report);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>The child's code with the characters Excel forbids removed, at most 31 characters, unique in the workbook.</summary>
    internal static string SheetName(string code, ISet<string> taken)
    {
        var clean = string.Concat(code.Where(c => !"[]:*?/\\".Contains(c))).Trim().Trim('\'');
        var name = clean.Length == 0 ? "فرع" : clean.Length > 31 ? clean[..31] : clean;
        var unique = name;
        for (var n = 2; !taken.Add(unique); n++)
        {
            var suffix = $" ({n})";
            unique = name[..Math.Min(name.Length, 31 - suffix.Length)] + suffix;
        }

        return unique;
    }

    private static void Prepare(IXLWorksheet ws, BranchReport report, int lastColumn, string title)
    {
        ws.RightToLeft = true;
        ws.Style.Font.FontName = ReportLook.Font;
        ws.Style.Font.FontSize = 10;
        ws.Style.Font.FontColor = ReportLook.Text;
        ws.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.ShowGridLines = false;

        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.PagesWide = 1;
        ws.PageSetup.PagesTall = 0;
        ws.PageSetup.Footer.Left.AddText($"أُنشئ في {report.GeneratedAt:yyyy-MM-dd HH:mm}");
        var center = ws.PageSetup.Footer.Center;
        center.AddText("صفحة ");
        center.AddText(XLHFPredefinedText.PageNumber);
        center.AddText(" من ");
        center.AddText(XLHFPredefinedText.NumberOfPages);
        ws.PageSetup.Footer.Right.AddText(report.NodeCode);

        // Top band: company, title and what the report is about, then a thin wheat line.
        var band = new[]
        {
            (report.CompanyName, 16d, 28d),
            ($"{title} — {report.NodeCode} · {report.NodeName}", 12d, 22d),
            ($"المشروع: {report.ProjectCode} · {report.ProjectName}   |   الكمية الإنتاجية: {report.ProductionQuantity.ToString(CultureInfo.InvariantCulture)}   |   تاريخ الإنشاء: {report.GeneratedAt:yyyy-MM-dd HH:mm}", 10d, 20d),
        };
        for (var i = 0; i < band.Length; i++)
        {
            var row = i + 1;
            var range = ws.Range(row, 1, row, lastColumn).Merge();
            range.Style.Fill.BackgroundColor = i == 0 ? ReportLook.ForestDark : ReportLook.Forest;
            range.Style.Font.FontColor = XLColor.White;
            range.Style.Font.Bold = i < 2;
            range.Style.Font.FontSize = band[i].Item2;
            range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            range.Style.Alignment.Indent = 1;
            ws.Cell(row, 1).Value = band[i].Item1;
            ws.Row(row).Height = band[i].Item3;
        }

        ws.Range(BandRows + 1, 1, BandRows + 1, lastColumn).Merge().Style.Fill.BackgroundColor = ReportLook.Wheat;
        ws.Row(BandRows + 1).Height = 3;
    }

    private static void BackLink(IXLWorksheet ws, IXLWorksheet summary, int row)
    {
        var cell = ws.Cell(row, 1);
        cell.Value = "← الملخص العام";
        cell.SetHyperlink(new XLHyperlink(summary.Cell(1, 1)));
        cell.Style.Font.FontColor = ReportLook.DataBar;
        cell.Style.Font.Underline = XLFontUnderlineValues.Single;
        cell.Style.Font.Bold = true;
    }

    private static void Card(IXLWorksheet ws, int row, int column, int span, string label, XLCellValue value, string format)
    {
        var labelRange = ws.Range(row, column, row, column + span - 1);
        var valueRange = ws.Range(row + 1, column, row + 1, column + span - 1);
        if (span > 1)
        {
            labelRange.Merge();
            valueRange.Merge();
        }

        ws.Cell(row, column).Value = label;
        ws.Cell(row + 1, column).Value = value;
        ws.Cell(row + 1, column).Style.NumberFormat.Format = format;

        labelRange.Style.Fill.BackgroundColor = ReportLook.WheatSoft;
        labelRange.Style.Font.FontSize = 9;
        labelRange.Style.Alignment.WrapText = true;
        labelRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        valueRange.Style.Fill.BackgroundColor = ReportLook.ForestSoft;
        valueRange.Style.Font.FontSize = 14;
        valueRange.Style.Font.Bold = true;
        valueRange.Style.Font.FontColor = ReportLook.Forest;
        valueRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        var box = ws.Range(row, column, row + 1, column + span - 1);
        box.Style.Border.OutsideBorderColor = XLColor.White;
        box.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        ws.Row(row).Height = 22;
        ws.Row(row + 1).Height = 28;
    }

    private static void SectionTitle(IXLWorksheet ws, int row, int lastColumn, string title)
    {
        var range = ws.Range(row, 1, row, lastColumn).Merge();
        range.Style.Fill.BackgroundColor = ReportLook.WheatSoft;
        range.Style.Font.Bold = true;
        range.Style.Font.FontSize = 12;
        range.Style.Font.FontColor = ReportLook.Forest;
        range.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
        range.Style.Border.BottomBorderColor = ReportLook.Wheat;
        range.Style.Alignment.Indent = 1;
        ws.Cell(row, 1).Value = title;
        ws.Row(row).Height = 24;
    }

    private static void HeaderRow(IXLWorksheet ws, int row, IReadOnlyList<string> headers)
    {
        for (var c = 0; c < headers.Count; c++)
        {
            ws.Cell(row, c + 1).Value = headers[c];
        }

        var range = ws.Range(row, 1, row, headers.Count);
        range.Style.Fill.BackgroundColor = ReportLook.Forest;
        range.Style.Font.FontColor = XLColor.White;
        range.Style.Font.Bold = true;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        range.Style.Alignment.WrapText = true;
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.OutsideBorderColor = ReportLook.ForestDark;
        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorderColor = ReportLook.ForestDark;
        ws.Row(row).Height = 32;
    }

    /// <summary>Grid lines and zebra for the body of a table.</summary>
    private static void Body(IXLWorksheet ws, int firstRow, int lastRow, int lastColumn)
    {
        if (lastRow < firstRow)
        {
            return;
        }

        var body = ws.Range(firstRow, 1, lastRow, lastColumn);
        body.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        body.Style.Border.OutsideBorderColor = ReportLook.Grid;
        body.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        body.Style.Border.InsideBorderColor = ReportLook.Grid;
        for (var row = firstRow; row <= lastRow; row++)
        {
            if ((row - firstRow) % 2 == 1)
            {
                ws.Range(row, 1, row, lastColumn).Style.Fill.BackgroundColor = ReportLook.Zebra;
            }
        }
    }

    private static void ProgressBar(IXLWorksheet ws, int firstRow, int lastRow, int column)
    {
        if (lastRow < firstRow)
        {
            return;
        }

        var range = ws.Range(firstRow, column, lastRow, column);
        range.Style.NumberFormat.Format = ItemColumn.Percent;
        range.AddConditionalFormat().DataBar(ReportLook.DataBar).LowestValue().Maximum(XLCFContentType.Number, 1);
    }

    private static void Status(IXLCell cell, BranchItemStatus status)
    {
        var (foreground, background) = ReportLook.StatusColors(status);
        cell.Value = ReportLook.Status(status);
        cell.Style.Font.FontColor = foreground;
        cell.Style.Fill.BackgroundColor = background;
        cell.Style.Font.Bold = true;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void Widths(IXLWorksheet ws, params double[] widths)
    {
        for (var i = 0; i < widths.Length; i++)
        {
            ws.Column(i + 1).Width = widths[i];
        }
    }

    private static void SetDate(IXLCell cell, DateOnly? date)
    {
        if (date is { } value)
        {
            cell.Value = value.ToDateTime(TimeOnly.MinValue);
            cell.Style.NumberFormat.Format = ItemColumn.Date;
        }

        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    // ---------------------------------------------------------------- summary

    private static void WriteSummary(IXLWorksheet ws, BranchReport report, List<(BranchReportSection Section, IXLWorksheet Sheet)> sheets)
    {
        var cost = report.IncludesCost;
        var lastColumn = cost ? 13 : 10;
        Widths(ws, 16, 36, 12, 20, 16, 14, 14, 14, 14, 14, 15, 15, 15);
        Prepare(ws, report, lastColumn, "تقرير إنجاز الفرع");
        ws.PageSetup.SetRowsToRepeatAtTop(1, BandRows);

        var t = report.Summary;
        var row = BandRows + 3;
        SectionTitle(ws, row, lastColumn, "مؤشرات الفرع");
        row += 2;

        (string Label, XLCellValue Value, string Format)[][] groups =
        [
            [
                ("الإنجاز العام", t.Progress / 100m, ItemColumn.Percent), ("عدد الأصناف", t.Items, ItemColumn.Count), ("منجزة", t.Done, ItemColumn.Count),
                ("قيد التنفيذ", t.InProgress, ItemColumn.Count), ("لم تبدأ", t.NotStarted, ItemColumn.Count),
                ("أصناف تصنيع", t.Made, ItemColumn.Count), ("أصناف شراء", t.Bought, ItemColumn.Count),
                ("أصناف تجميع", t.Assembled, ItemColumn.Count),
            ],
            [
                ("عمليات منجزة", t.OperationsDone, ItemColumn.Count), ("عمليات متبقية", t.OperationsTotal - t.OperationsDone, ItemColumn.Count),
                ("ساعات مخططة", t.PlannedHours, ItemColumn.Number), ("ساعات منجزة", t.DoneHours, ItemColumn.Number),
                ("ساعات متبقية", t.RemainingHours, ItemColumn.Number),
                ("مشتريات مستلمة", t.PurchasesReceived, ItemColumn.Count), ("مشتريات مفتوحة", t.PurchasesOpen, ItemColumn.Count),
            ],
        ];
        List<(string Label, XLCellValue Value, string Format)> third =
        [
            ("مهام منجزة", t.TasksDone, ItemColumn.Count), ("مهام مفتوحة", t.TasksOpen, ItemColumn.Count), ("مهام متأخرة", t.TasksLate, ItemColumn.Count),
        ];
        if (t.Cost is { } c)
        {
            third.Add(("الكلفة الإجمالية", c.Total, ItemColumn.Number));
            third.Add(("المنفَّذ (تقدير بالإنجاز)", c.Executed, ItemColumn.Number));
            third.Add(("المتبقي", c.Remaining, ItemColumn.Number));
        }

        foreach (var group in groups.Append([.. third]))
        {
            for (var i = 0; i < group.Length; i++)
            {
                Card(ws, row, i + 1, 1, group[i].Label, group[i].Value, group[i].Format);
            }

            row += 3;
        }

        // Direct children.
        SectionTitle(ws, row, lastColumn, "الفروع المباشرة");
        row += 1;
        List<string> headers = ["الرمز", "الاسم", "القرار", "المسؤول", "الإنجاز", "الحالة", "ساعات متبقية", "مشتريات مفتوحة", "مهام مفتوحة", "مهام متأخرة"];
        if (cost)
        {
            headers.AddRange(["الكلفة الإجمالية", "المنفَّذ (تقدير)", "المتبقي"]);
        }

        HeaderRow(ws, row, headers);
        var first = row + 1;
        row = first;
        foreach (var (section, sheet) in sheets)
        {
            var root = section.Root;
            var totals = section.Totals;
            var link = ws.Cell(row, 1);
            link.Value = section.Code;
            link.SetHyperlink(new XLHyperlink(sheet.Cell(1, 1)));
            link.Style.Font.FontColor = ReportLook.DataBar;
            link.Style.Font.Underline = XLFontUnderlineValues.Single;
            ws.Cell(row, 2).Value = section.Name;
            ws.Cell(row, 3).Value = ReportLook.Decision(root.Decision);
            ws.Cell(row, 4).Value = root.OwnerName ?? string.Empty;
            ws.Cell(row, 5).Value = root.Progress / 100m;
            Status(ws.Cell(row, 6), root.Status);
            ws.Cell(row, 7).Value = totals.RemainingHours;
            ws.Cell(row, 8).Value = totals.PurchasesOpen;
            ws.Cell(row, 9).Value = totals.TasksOpen;
            ws.Cell(row, 10).Value = totals.TasksLate;
            if (cost && root.Cost is { } rootCost)
            {
                ws.Cell(row, 11).Value = rootCost.Total;
                ws.Cell(row, 12).Value = rootCost.Executed;
                ws.Cell(row, 13).Value = rootCost.Remaining;
            }

            row++;
        }

        Body(ws, first, row - 1, lastColumn);
        ProgressBar(ws, first, row - 1, 5);
        ws.Range(first, 7, row - 1, 7).Style.NumberFormat.Format = ItemColumn.Number;
        ws.Range(first, 8, row - 1, 10).Style.NumberFormat.Format = ItemColumn.Count;
        if (cost)
        {
            ws.Range(first, 11, row - 1, 13).Style.NumberFormat.Format = ItemColumn.Number;
        }


        for (var r = first; r < row; r++)
        {
            Status(ws.Cell(r, 6), sheets[r - first].Section.Root.Status);
        }

        ws.Range(first, 7, row - 1, lastColumn).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        // What remains.
        row += 1;
        SectionTitle(ws, row, lastColumn, "ما تبقّى");
        row += 1;
        var remainingHeader = new[] { "الرمز", "الاسم", "القرار", "المسؤول", "الإنجاز", "الفرع", "ما ينقص" };
        HeaderRow(ws, row, remainingHeader);
        ws.Range(row, 7, row, lastColumn).Merge();
        var remainingFirst = row + 1;
        row = remainingFirst;
        foreach (var item in report.Remaining)
        {
            ws.Cell(row, 1).Value = item.Code;
            ws.Cell(row, 2).Value = ReportLook.Indented(item.Name, item.Level);
            ws.Cell(row, 3).Value = ReportLook.Decision(item.Decision);
            ws.Cell(row, 4).Value = item.OwnerName ?? string.Empty;
            ws.Cell(row, 5).Value = item.Progress / 100m;
            ws.Cell(row, 6).Value = item.Branch;
            ws.Range(row, 7, row, lastColumn).Merge().FirstCell().Value = item.Missing;
            row++;
        }

        if (report.Remaining.Count == 0)
        {
            ws.Range(row, 1, row, lastColumn).Merge().FirstCell().Value = "لا شيء متبقٍّ: كل أصناف الفرع منجزة.";
            row++;
        }

        Body(ws, remainingFirst, row - 1, lastColumn);
        ProgressBar(ws, remainingFirst, remainingFirst + report.Remaining.Count - 1, 5);
        ws.Range(remainingFirst, 3, row - 1, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    // ---------------------------------------------------------------- one direct child

    private static void WriteSection(IXLWorksheet ws, IXLWorksheet summary, BranchReport report, BranchReportSection section)
    {
        var columns = ItemColumn.For(report.IncludesCost);
        var last = columns.Count;
        for (var i = 0; i < last; i++)
        {
            ws.Column(i + 1).Width = columns[i].Width;
        }

        Prepare(ws, report, last, $"تقرير إنجاز الفرع {section.Code}");
        BackLink(ws, summary, BandRows + 2);

        // KPI row of the child.
        var t = section.Totals;
        (string Label, XLCellValue Value, string Format)[] cards =
        [
            ("الإنجاز", t.Progress / 100m, ItemColumn.Percent), ("عدد الأصناف", t.Items, ItemColumn.Count), ("منجزة", t.Done, ItemColumn.Count),
            ("قيد التنفيذ", t.InProgress, ItemColumn.Count), ("لم تبدأ", t.NotStarted, ItemColumn.Count),
            ("ساعات متبقية", t.RemainingHours, ItemColumn.Number), ("مشتريات مفتوحة", t.PurchasesOpen, ItemColumn.Count),
            ("مهام مفتوحة", t.TasksOpen, ItemColumn.Count), ("مهام متأخرة", t.TasksLate, ItemColumn.Count),
        ];
        var kpiRow = BandRows + 3;
        var column = 1;
        foreach (var card in cards)
        {
            Card(ws, kpiRow, column, 2, card.Label, card.Value, card.Format);
            column += 2;
        }

        if (t.Cost is { } cost)
        {
            Card(ws, kpiRow, column, 2, "الكلفة الإجمالية", cost.Total, ItemColumn.Number);
            Card(ws, kpiRow, column + 2, 2, "المنفَّذ (تقدير)", cost.Executed, ItemColumn.Number);
            Card(ws, kpiRow, column + 4, 2, "المتبقي", cost.Remaining, ItemColumn.Number);
        }

        // Group row and header row.
        var groupRow = kpiRow + 3;
        var headerRow = groupRow + 1;
        HeaderRow(ws, headerRow, [.. columns.Select(c => c.Header)]);
        var start = 0;
        while (start < last)
        {
            var end = start;
            while (end + 1 < last && columns[end + 1].Group == columns[start].Group)
            {
                end++;
            }

            var range = ws.Range(groupRow, start + 1, groupRow, end + 1).Merge();
            range.Style.Fill.BackgroundColor = ReportLook.ForestSoft;
            range.Style.Font.Bold = true;
            range.Style.Font.FontColor = ReportLook.Forest;
            range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            range.Style.Border.OutsideBorderColor = ReportLook.Wheat;
            ws.Cell(groupRow, start + 1).Value = columns[start].Group;
            start = end + 1;
        }

        ws.Row(groupRow).Height = 22;

        var first = headerRow + 1;
        var row = first;
        foreach (var item in section.Items)
        {
            for (var c = 0; c < last; c++)
            {
                var cell = ws.Cell(row, c + 1);
                cell.Value = columns[c].Value(item);
                if (columns[c].Format is { } format)
                {
                    cell.Style.NumberFormat.Format = format;
                }
            }

            row++;
        }

        var lastRow = row - 1;
        Body(ws, first, lastRow, last);
        var progressColumn = Index(columns, "الإنجاز") + 1;
        var statusColumn = Index(columns, "الحالة") + 1;
        ProgressBar(ws, first, lastRow, progressColumn);
        for (var r = first; r <= lastRow; r++)
        {
            Status(ws.Cell(r, statusColumn), section.Items[r - first].Status);
        }

        // Numbers and short values are centred; names and long text keep the sheet's reading direction.
        for (var c = 0; c < last; c++)
        {
            if (columns[c].Format is not null || columns[c].Header is "القرار" or "الوحدة" or "المراحل المنجزة" or "مستلم")
            {
                ws.Range(first, c + 1, lastRow, c + 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }
        }

        ws.Range(headerRow, 1, lastRow, last).SetAutoFilter();
        ws.SheetView.FreezeRows(headerRow);
        ws.SheetView.FreezeColumns(2);
        ws.PageSetup.SetRowsToRepeatAtTop(groupRow, headerRow);
    }

    private static int Index(IReadOnlyList<ItemColumn> columns, string header)
    {
        for (var i = 0; i < columns.Count; i++)
        {
            if (columns[i].Header == header)
            {
                return i;
            }
        }

        return 0;
    }

    // ---------------------------------------------------------------- tasks and purchases

    private static void WriteTasks(IXLWorksheet ws, IXLWorksheet summary, BranchReport report)
    {
        string[] headers = ["الفرع", "رمز الصنف", "اسم الصنف", "رقم المهمة", "العنوان", "المكلَّف", "الحالة", "تاريخ الاستحقاق", "متأخرة"];
        Widths(ws, 14, 16, 36, 16, 40, 22, 14, 15, 10);
        Prepare(ws, report, headers.Length, "مهام الفرع");
        BackLink(ws, summary, BandRows + 2);
        var headerRow = BandRows + 3;
        HeaderRow(ws, headerRow, headers);

        var row = headerRow + 1;
        foreach (var task in report.Tasks)
        {
            ws.Cell(row, 1).Value = task.Branch;
            ws.Cell(row, 2).Value = task.ItemCode;
            ws.Cell(row, 3).Value = task.ItemName;
            ws.Cell(row, 4).Value = task.Number;
            ws.Cell(row, 5).Value = task.Title;
            ws.Cell(row, 6).Value = task.Assignee ?? string.Empty;
            ws.Cell(row, 7).Value = ReportLook.Task(task.Status);
            SetDate(ws.Cell(row, 8), task.DueDate);
            ws.Cell(row, 9).Value = ReportLook.YesNo(task.Late);
            if (task.Late)
            {
                ws.Cell(row, 9).Style.Font.FontColor = ReportLook.StatusColors(BranchItemStatus.NotStarted).Foreground;
                ws.Cell(row, 9).Style.Font.Bold = true;
            }

            row++;
        }

        Finish(ws, headerRow, row - 1, headers.Length, report.Tasks.Count == 0 ? "لا توجد مهام على أصناف هذا الفرع." : null);
        ws.Range(headerRow + 1, 7, row - 1, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void WritePurchases(IXLWorksheet ws, IXLWorksheet summary, BranchReport report)
    {
        string[] headers = ["الفرع", "رمز الصنف", "اسم الصنف", "رقم الطلب", "المرحلة الحالية", "المراحل المنجزة", "المورّد", "الوصول المتوقع", "مستلم"];
        Widths(ws, 14, 16, 36, 16, 30, 13, 26, 15, 10);
        Prepare(ws, report, headers.Length, "مشتريات الفرع");
        BackLink(ws, summary, BandRows + 2);
        var headerRow = BandRows + 3;
        HeaderRow(ws, headerRow, headers);

        var row = headerRow + 1;
        foreach (var purchase in report.Purchases)
        {
            ws.Cell(row, 1).Value = purchase.Branch;
            ws.Cell(row, 2).Value = purchase.ItemCode;
            ws.Cell(row, 3).Value = purchase.ItemName;
            ws.Cell(row, 4).Value = purchase.Number;
            ws.Cell(row, 5).Value = purchase.Stage;
            ws.Cell(row, 6).Value = $"{purchase.StagesDone}/{purchase.StageCount}";
            ws.Cell(row, 7).Value = purchase.Suppliers;
            SetDate(ws.Cell(row, 8), purchase.Eta);
            ws.Cell(row, 9).Value = ReportLook.YesNo(purchase.Received);
            row++;
        }

        Finish(ws, headerRow, row - 1, headers.Length, report.Purchases.Count == 0 ? "لا توجد طلبات شراء على أصناف هذا الفرع." : null);
        ws.Range(headerRow + 1, 6, row - 1, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void Finish(IXLWorksheet ws, int headerRow, int lastRow, int lastColumn, string? emptyMessage)
    {
        if (emptyMessage is not null)
        {
            lastRow = headerRow + 1;
            ws.Range(lastRow, 1, lastRow, lastColumn).Merge().FirstCell().Value = emptyMessage;
        }

        Body(ws, headerRow + 1, lastRow, lastColumn);
        ws.Range(headerRow, 1, lastRow, lastColumn).SetAutoFilter();
        ws.SheetView.FreezeRows(headerRow);
        ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
    }
}
