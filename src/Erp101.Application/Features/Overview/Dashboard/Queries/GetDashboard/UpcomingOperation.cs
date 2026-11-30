using Erp101.Domain.Production;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

public sealed record UpcomingOperation(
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
