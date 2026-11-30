using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionSchedule;

/// <summary>
/// One Gantt bar. <see cref="Executor"/> is who does it: the workstation's name (internal), the department's name
/// (company) or the subcontractor (external). <see cref="Late"/> follows R14.
/// </summary>
public sealed record ScheduleItem(
    Guid OperationId,
    Guid NodeId,
    string NodeCode,
    string NodeName,
    int NodeLevel,
    Guid ProjectId,
    string ProjectCode,
    int Sequence,
    string Name,
    OperationLocation Location,
    string Executor,
    Guid? WorkstationId,
    DateOnly EarliestStart,
    DateOnly LatestFinish,
    decimal ProgressPercent,
    bool Completed,
    bool Late,
    QcStatus QcStatus);
