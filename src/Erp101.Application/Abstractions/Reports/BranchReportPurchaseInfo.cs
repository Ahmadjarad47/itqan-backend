namespace Erp101.Application.Abstractions.Reports;

/// <summary>The latest purchase request of a bought component.</summary>
public sealed record BranchReportPurchaseInfo(string Number, string Stage, int StagesDone, int StageCount, string Suppliers, DateOnly? Eta, bool Received);
