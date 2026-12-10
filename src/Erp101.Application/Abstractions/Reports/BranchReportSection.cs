namespace Erp101.Application.Abstractions.Reports;

/// <summary>One direct child of the chosen node: its figures and every item under it (itself first), depth first.</summary>
public sealed record BranchReportSection(
    string Code,
    string Name,
    BranchReportItem Root,
    BranchReportTotals Totals,
    IReadOnlyList<BranchReportItem> Items);
