namespace Erp101.Infrastructure.Realtime;

/// <summary>
/// What a client receives as <c>changed</c> (spec 09 §6): which area, which kind of record, which one and what happened. Ids only; the client
/// refetches with its own permissions. <paramref name="Action"/> is <c>created</c>, <c>updated</c> or <c>deleted</c>.
/// </summary>
public sealed record LiveMessage(string Topic, string Entity, Guid Id, string Action);
