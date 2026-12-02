using Erp101.Domain.Production;

namespace Erp101.Domain.UnitTests.Production;

/// <summary>Rules L2 to L13 of docs/modules/12-routing-lines.md.</summary>
public sealed class LinesRatesAndGroupsTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);
    private static readonly Guid Node = Guid.CreateVersion7();

    private static RoutingOperation Operation(
        int sequence,
        OperationLocation location = OperationLocation.External,
        string party = "Acme",
        OperationCostMode mode = OperationCostMode.Hourly,
        decimal machine = 0,
        decimal worker = 0,
        decimal lump = 0,
        decimal external = 0,
        decimal setup = 60,
        decimal run = 30) =>
        RoutingOperation.Create(Node, new OperationPlan(
            sequence, "op", "", location, null, null, 0, party, external, Today, Today, 8, setup, run, "", mode, lump, machine, worker));

    private static readonly Dictionary<Guid, decimal> None = [];

    // ----- rates (L2, L3)

    [Fact]
    public void The_price_in_force_is_the_latest_one_dated_on_or_before_the_day_L2()
    {
        var station = Workstation.Create("WS-1", "Lathe", 50, Guid.CreateVersion7());
        station.AddRate(60, Today);
        station.AddRate(70, Today.AddDays(10));

        Assert.Equal(50, station.RateOn(Today.AddDays(-1)));
        Assert.Equal(60, station.RateOn(Today));
        Assert.Equal(60, station.RateOn(Today.AddDays(9)));
        Assert.Equal(70, station.RateOn(Today.AddDays(10)));
        Assert.Equal(0, station.RateOn(new DateOnly(1999, 1, 1))); // before the baseline there is no price
    }

    [Fact]
    public void A_date_has_one_price_and_a_price_in_force_cannot_be_removed_L3()
    {
        var station = Workstation.Create("WS-1", "Lathe", 50, Guid.CreateVersion7());

        Assert.Equal("Workstation.RateDateTaken", station.AddRate(55, Workstation.BaselineDate).Error.Code);
        station.AddRate(60, Today.AddDays(5));
        station.AddRate(65, Today.AddDays(-3));
        var future = station.Rates.Single(r => r.EffectiveFrom == Today.AddDays(5));
        var past = station.Rates.Single(r => r.EffectiveFrom == Today.AddDays(-3));

        Assert.Equal("Workstation.RateLocked", station.RemoveRate(past.Id, Today).Error.Code);
        Assert.True(station.RemoveRate(future.Id, Today).IsSuccess);
        Assert.Equal("Workstation.RateNotFound", station.RemoveRate(future.Id, Today).Error.Code);
        Assert.Equal(3, station.RatesRevision); // two prices added, one removed; the refused calls changed nothing
    }

    // ----- costing (L5, L7, L7b, L8, L9)

    [Fact]
    public void By_the_hour_the_operations_own_machine_and_worker_prices_are_used_L5_L7()
    {
        // setup 60 min over a lot of 2 + run 30 min, at 60 + 20 an hour: (30 + 30) / 60 × 80... = 0.5 h × 80 + 0.5 h × 80
        var operation = Operation(10, OperationLocation.Internal, machine: 60, worker: 20);

        Assert.Equal((60m / 60 * 80 / 2) + (30m / 60 * 80), OperationCosting.UnitCost(operation, None, 2));
    }

    [Fact]
    public void A_lump_sum_is_the_whole_cost_and_the_consumables_do_not_add_to_it_L7b()
    {
        var operation = Operation(10, OperationLocation.Internal, mode: OperationCostMode.Lump, lump: 75, machine: 60);
        var material = Guid.CreateVersion7();
        operation.SetConsumables([(material, 2)]);

        Assert.Equal(75m, OperationCosting.UnitCost(operation, new Dictionary<Guid, decimal> { [material] = 10 }, 5));
    }

    [Fact]
    public void Another_part_of_the_company_is_costed_like_a_contractor_L8()
    {
        Assert.Equal(12m, OperationCosting.UnitCost(Operation(10, OperationLocation.Company, external: 12), None, 4));
        Assert.Equal(12m, OperationCosting.UnitCost(Operation(10, OperationLocation.External, external: 12), None, 4));
    }

    [Fact]
    public void Old_company_work_priced_by_hours_keeps_its_calculation_until_edited_L9()
    {
        var old = RoutingOperation.Create(Node, new OperationPlan(10, "op", "", OperationLocation.Company, null, null, 20, "", 0, Today, Today, 4, 0, 0, ""));

        Assert.Equal(20m, OperationCosting.UnitCost(old, None, 4)); // 4 h × 20 over a lot of 4
    }

    // ----- groups (L10 to L12)

    [Fact]
    public void Consecutive_operations_at_the_same_party_can_be_grouped_L10()
    {
        var route = new[] { Operation(10), Operation(20), Operation(30) };

        Assert.True(OperationGroups.CanGroup(route, [route[0].Id, route[1].Id]).IsSuccess);
        Assert.True(OperationGroups.CanGroup(route, [route[1].Id, route[2].Id]).IsSuccess);
        Assert.Equal("OperationGroup.NotConsecutive", OperationGroups.CanGroup(route, [route[0].Id, route[2].Id]).Error.Code);
        Assert.Equal("OperationGroup.TooFew", OperationGroups.CanGroup(route, [route[0].Id]).Error.Code);
    }

    [Fact]
    public void A_group_needs_one_party_outside_the_factory_and_no_double_membership_L10()
    {
        var other = new[] { Operation(10), Operation(20, party: "Other") };
        var floor = new[] { Operation(10, OperationLocation.Internal), Operation(20, OperationLocation.Internal) };
        var same = new[] { Operation(10, party: "acme"), Operation(20, party: " ACME ") };
        var grouped = new[] { Operation(10), Operation(20) };
        grouped[0].SetGroup(Guid.CreateVersion7());

        Assert.Equal("OperationGroup.DifferentPlace", OperationGroups.CanGroup(other, [other[0].Id, other[1].Id]).Error.Code);
        Assert.Equal("OperationGroup.DifferentPlace", OperationGroups.CanGroup(floor, [floor[0].Id, floor[1].Id]).Error.Code);
        Assert.True(OperationGroups.CanGroup(same, [same[0].Id, same[1].Id]).IsSuccess);
        Assert.Equal("OperationGroup.AlreadyGrouped", OperationGroups.CanGroup(grouped, [grouped[0].Id, grouped[1].Id]).Error.Code);
    }

    [Fact]
    public void A_group_is_costed_once_at_its_own_price_instead_of_its_members_L11()
    {
        var route = new[] { Operation(10, external: 40), Operation(20, external: 30), Operation(30, external: 5) };
        var group = Guid.CreateVersion7();
        route[0].SetGroup(group);
        route[1].SetGroup(group);

        Assert.Equal(75m + 5m, OperationCosting.RouteUnitCost(route, new Dictionary<Guid, decimal> { [group] = 75 }, None, 1));
        Assert.Equal(75m, OperationCosting.RouteUnitCost(route.Take(2), new Dictionary<Guid, decimal> { [group] = 75 }, None, 1));
    }

    [Fact]
    public void The_group_window_is_the_earliest_hand_over_and_the_latest_finish_L11()
    {
        var first = RoutingOperation.Create(Node, new OperationPlan(10, "a", "", OperationLocation.External, null, null, 0, "Acme", 1, Today, Today.AddDays(2), 1, 0, 0, ""));
        var second = RoutingOperation.Create(Node, new OperationPlan(20, "b", "", OperationLocation.External, null, null, 0, "Acme", 1, Today.AddDays(1), Today.AddDays(5), 1, 0, 0, ""));

        Assert.Equal((Today, Today.AddDays(5)), OperationGroups.Window([first, second]));
    }

    [Fact]
    public void A_change_that_breaks_a_group_is_found_L12()
    {
        var route = new[] { Operation(10), Operation(20), Operation(30) };
        var group = Guid.CreateVersion7();
        route[0].SetGroup(group);
        route[1].SetGroup(group);
        Assert.Null(OperationGroups.FirstBroken(route));

        route[1].UpdatePlan(new OperationPlan(25, "op", "", OperationLocation.External, null, null, 0, "Acme", 0, Today, Today, 8, 0, 0, ""));
        Assert.Null(OperationGroups.FirstBroken(route)); // still next to each other

        route[2].UpdatePlan(new OperationPlan(22, "op", "", OperationLocation.External, null, null, 0, "Acme", 0, Today, Today, 8, 0, 0, ""));
        Assert.Equal(group, OperationGroups.FirstBroken(route)); // another operation sits between them now

        route[2].UpdatePlan(new OperationPlan(30, "op", "", OperationLocation.External, null, null, 0, "Acme", 0, Today, Today, 8, 0, 0, ""));
        route[1].UpdatePlan(new OperationPlan(25, "op", "", OperationLocation.External, null, null, 0, "Moved", 0, Today, Today, 8, 0, 0, ""));
        Assert.Equal(group, OperationGroups.FirstBroken(route)); // the party changed

        route[1].SetGroup(null);
        Assert.Equal(group, OperationGroups.FirstBroken(route)); // one member is left alone (L13)
    }

    [Fact]
    public void A_station_keeps_its_line_and_department()
    {
        var line = Line.Create("L-1", "  Heavy  ");
        var station = Workstation.Create("WS-1", "Press", 10, Guid.CreateVersion7(), line.Id);

        Assert.Equal("Heavy", line.Name);
        Assert.Equal(line.Id, station.LineId);
        station.Update("WS-1", "Press", station.DepartmentId, null);
        Assert.Null(station.LineId);
    }
}
