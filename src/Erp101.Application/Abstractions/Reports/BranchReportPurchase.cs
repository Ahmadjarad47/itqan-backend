namespace Erp101.Application.Abstractions.Reports;

public sealed record BranchReportPurchase(
    string Branch,
    string ItemCode,
    string ItemName,
    string Number,
    string Stage,
    int StagesDone,
    int StageCount,
    string Suppliers,
    DateOnly? Eta,
    bool Received);
