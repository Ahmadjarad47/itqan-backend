namespace Erp101.Application.Abstractions.Reports;

/// <summary>Executed is an estimate: total cost times the progress of the component, not money actually spent.</summary>
public sealed record BranchReportCost(decimal UnitCost, decimal Total, decimal Executed, decimal Remaining);
