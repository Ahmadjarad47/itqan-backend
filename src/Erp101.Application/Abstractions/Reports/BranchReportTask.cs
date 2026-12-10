using Erp101.Domain.Tasks;

namespace Erp101.Application.Abstractions.Reports;

public sealed record BranchReportTask(
    string Branch,
    string ItemCode,
    string ItemName,
    string Number,
    string Title,
    string? Assignee,
    WorkTaskStatus Status,
    DateOnly DueDate,
    bool Late);
