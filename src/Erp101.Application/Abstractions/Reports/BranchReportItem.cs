using Erp101.Domain.Bom;

namespace Erp101.Application.Abstractions.Reports;

/// <summary>One component. <see cref="Level"/> is relative to the chosen node. Sections that do not apply are null.</summary>
public sealed record BranchReportItem(
    string Code,
    string Name,
    int Level,
    SourcingDecision? Decision,
    string? OwnerName,
    decimal Quantity,
    UnitOfMeasure Unit,
    decimal TotalQuantity,
    decimal Progress,
    BranchItemStatus Status,
    BranchReportOperations? Operations,
    BranchReportPurchaseInfo? Purchase,
    BranchReportTaskCounts Tasks,
    BranchReportCost? Cost);
