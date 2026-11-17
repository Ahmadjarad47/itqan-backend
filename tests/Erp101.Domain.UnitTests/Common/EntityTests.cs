using Erp101.Domain.Common;

namespace Erp101.Domain.UnitTests.Common;

public sealed class EntityTests
{
    private sealed class Sample : Entity
    {
        public void Raise() => RaiseDomainEvent(new SampleEvent());
    }

    private sealed record SampleEvent : DomainEvent;

    [Fact]
    public async Task New_entities_get_time_ordered_uuid_v7_ids()
    {
        var first = new Sample();
        await Task.Delay(5);
        var second = new Sample();

        Assert.Equal(7, first.Id.Version);

        // The first 48 bits (12 hex chars) are the millisecond timestamp, which is what PostgreSQL indexes sort on.
        // Guid.CompareTo uses .NET's mixed-endian layout, so compare the text form instead.
        Assert.True(string.CompareOrdinal(first.Id.ToString()[..13], second.Id.ToString()[..13]) < 0);
    }

    [Fact]
    public void A_new_entity_matches_version_zero_only()
    {
        var entity = new Sample();

        Assert.True(entity.HasVersion(0));
        Assert.False(entity.HasVersion(1));
    }

    [Fact]
    public void Domain_events_are_collected_until_cleared()
    {
        var entity = new Sample();
        entity.Raise();

        Assert.Single(entity.DomainEvents);

        entity.ClearDomainEvents();
        Assert.Empty(entity.DomainEvents);
    }
}
