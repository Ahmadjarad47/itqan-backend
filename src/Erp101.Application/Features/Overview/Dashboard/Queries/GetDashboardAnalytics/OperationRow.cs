using Erp101.Domain.Production;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

public sealed record OperationRow(
    Guid OperationId,
    Guid NodeId,
    string NodeName,
    int Sequence,
    string Name,
    OperationLocation Location,
    DateOnly EarliestStart,
    DateOnly LatestFinish,
    decimal ProgressPercent,
    bool Late);
