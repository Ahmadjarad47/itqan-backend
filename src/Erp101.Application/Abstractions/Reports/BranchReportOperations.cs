namespace Erp101.Application.Abstractions.Reports;

public sealed record BranchReportOperations(int Total, int Done, int InProgress, int NotStarted, decimal PlannedHours, decimal DoneHours, decimal RemainingHours);
