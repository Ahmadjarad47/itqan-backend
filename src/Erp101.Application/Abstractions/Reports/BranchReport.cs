namespace Erp101.Application.Abstractions.Reports;

/// <summary>
/// Everything the branch workbook shows, as plain data. <see cref="Sections"/> are the direct children of the chosen node
/// (or the node itself when it has none). <see cref="IncludesCost"/> is false for a caller without costing.view, and then
/// every cost value is null.
/// </summary>
public sealed record BranchReport(
    string CompanyName,
    string NodeCode,
    string NodeName,
    string ProjectCode,
    string ProjectName,
    int ProductionQuantity,
    DateTimeOffset GeneratedAt,
    bool IncludesCost,
    BranchReportTotals Summary,
    IReadOnlyList<BranchReportSection> Sections,
    IReadOnlyList<BranchReportRemaining> Remaining,
    IReadOnlyList<BranchReportTask> Tasks,
    IReadOnlyList<BranchReportPurchase> Purchases);
