namespace Erp101.IntegrationTests.Files;

/// <summary>A clock that stands still, to issue tokens in the past.</summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
