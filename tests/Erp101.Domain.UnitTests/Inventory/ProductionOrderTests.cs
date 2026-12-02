using Erp101.Domain.Inventory;

namespace Erp101.Domain.UnitTests.Inventory;

/// <summary>Rules C19 to C26 of docs/modules/13-bom-configurations.md on the order itself.</summary>
public sealed class ProductionOrderTests
{
    private static readonly Guid Card = Guid.CreateVersion7();

    private static ProductionOrder NewOrder(decimal required = 10)
    {
        var order = ProductionOrder.Create("WO-2027-001", Guid.CreateVersion7(), Guid.CreateVersion7(), 2, "CT-1", new DateOnly(2027, 1, 15));
        order.Require(Card, required);
        return order;
    }

    [Fact]
    public void Only_what_is_free_is_held_and_never_more_than_is_needed_C19()
    {
        var order = NewOrder(10);

        Assert.Equal(4, order.Reserve(Card, available: 4));
        var reservation = order.Reservations.Single();
        Assert.Equal(6, reservation.Missing);

        Assert.Equal(6, order.Reserve(Card, available: 100)); // C22: completes the rest, no more
        Assert.Equal(0, reservation.Missing);
        Assert.Equal(10, reservation.Hold);
    }

    [Fact]
    public void An_issue_for_the_order_takes_from_its_hold_first_C24()
    {
        var order = NewOrder(10);
        order.Reserve(Card, 8);

        var fromHold = order.Consume(Card, 5).Value;

        Assert.Equal(5, fromHold);
        Assert.Equal(3, order.Reservations.Single().Hold);
        Assert.Equal(5, order.Reservations.Single().Consumed);

        var beyond = order.Consume(Card, 6).Value; // 3 held, the other 3 came from free stock
        Assert.Equal(3, beyond);
        Assert.Equal(0, order.Reservations.Single().Hold);
    }

    [Fact]
    public void An_order_cannot_consume_a_card_it_does_not_need_C24()
    {
        var order = NewOrder();

        Assert.Equal(ProductionOrderErrors.NoReservation, order.Consume(Guid.CreateVersion7(), 1).Error);
    }

    [Fact]
    public void It_moves_to_production_once_C25()
    {
        var order = NewOrder();

        Assert.True(order.MarkStarted().IsSuccess);
        Assert.Equal(ProductionOrderStatus.InProduction, order.Status);
        Assert.Equal(ProductionOrderErrors.InvalidStatus, order.MarkStarted().Error);
    }

    [Fact]
    public void Cancelling_returns_what_is_still_held_and_only_once_C26()
    {
        var order = NewOrder(10);
        order.Reserve(Card, 8);
        order.Consume(Card, 3);

        var released = order.Cancel().Value;

        Assert.Equal([(Card, 5m)], released);
        Assert.Equal(ProductionOrderStatus.Cancelled, order.Status);
        Assert.False(order.IsActive);
        Assert.Equal(ProductionOrderErrors.InvalidStatus, order.Cancel().Error);
        Assert.Equal(ProductionOrderErrors.InvalidStatus, order.Consume(Card, 1).Error);
    }

    [Fact]
    public void Releasing_keeps_the_order_as_it_is_C26()
    {
        var order = NewOrder(10);
        order.Reserve(Card, 10);
        order.MarkStarted();

        var released = order.Release().Value;

        Assert.Equal(10, released.Single().Amount);
        Assert.Equal(ProductionOrderStatus.InProduction, order.Status);
        Assert.Equal(0, order.Reservations.Single().Hold);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Between_one_and_fifty_units(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ProductionOrder.Create("WO-1", Guid.CreateVersion7(), Guid.CreateVersion7(), quantity, "CT", new DateOnly(2027, 1, 1)));
    }

    [Fact]
    public void A_card_keeps_its_hold_and_what_is_free_apart_C19()
    {
        var card = Material.Create(
            new MaterialCard("M-1", "مادة", MaterialKind.Raw, Erp101.Domain.Bom.UnitOfMeasure.Kg, 0, 0, null, null, CostMethod.Fifo, MarginType.Percent, 0, string.Empty),
            0);

        card.AddReserved(4);
        card.AddReserved(-10); // never below zero

        Assert.Equal(0, card.Reserved);
        Assert.Equal(0, card.Available);
    }
}
