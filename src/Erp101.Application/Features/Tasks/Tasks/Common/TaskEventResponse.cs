using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

public sealed record TaskEventResponse(Guid Id, WorkTaskStatus Status, DateTimeOffset At, Guid? ById, string? ByName, string Note);
