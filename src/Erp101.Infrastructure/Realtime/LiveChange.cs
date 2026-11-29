namespace Erp101.Infrastructure.Realtime;

/// <summary>One record change waiting to be told to the interested clients.</summary>
public sealed record LiveChange(string Topic, string Entity, Guid Id, string Action, IReadOnlyList<string> Groups, Guid? TaskId);
