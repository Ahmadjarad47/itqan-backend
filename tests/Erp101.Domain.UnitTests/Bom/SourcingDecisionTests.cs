using Erp101.Domain.Bom;

namespace Erp101.Domain.UnitTests.Bom;

public sealed class SourcingDecisionTests
{
    [Theory]
    [InlineData(SourcingDecision.Make, true)]
    [InlineData(SourcingDecision.Assemble, true)]
    [InlineData(SourcingDecision.Buy, false)]
    [InlineData(null, false)]
    public void Make_and_assemble_are_done_in_house(SourcingDecision? decision, bool inHouse) =>
        Assert.Equal(inHouse, decision.IsInHouse());
}
