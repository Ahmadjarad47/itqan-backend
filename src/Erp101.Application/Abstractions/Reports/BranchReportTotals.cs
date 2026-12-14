namespace Erp101.Application.Abstractions.Reports;

/// <summary>The figures of one scope (the whole branch, or one direct child). Progress is 0-100.</summary>
public sealed record BranchReportTotals(
    decimal Progress,
    int Items,
    int Done,
    int InProgress,
    int NotStarted,
    int Made,
    int Bought,
    int Assembled,
    int Undecided,
    int OperationsTotal,
    int OperationsDone,
    int OperationsInProgress,
    int OperationsNotStarted,
    decimal PlannedHours,
    decimal DoneHours,
    decimal RemainingHours,
    int Purchases,
    int PurchasesReceived,
    int PurchasesOpen,
    int Tasks,
    int TasksDone,
    int TasksOpen,
    int TasksLate,
    BranchReportCost? Cost);
