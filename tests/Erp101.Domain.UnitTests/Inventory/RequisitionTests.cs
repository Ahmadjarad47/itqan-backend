using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Erp101.Domain.Production;

namespace Erp101.Domain.UnitTests.Inventory;

public sealed class RequisitionTests
{
    private static readonly DateOnly Day = new(2026, 11, 18);

    private static RequisitionData Data(int lines = 1) => new(
        Guid.CreateVersion7(), "", null, Day, Day.AddDays(3), null, "",
        [.. Enumerable.Range(0, lines).Select(_ => (Guid.CreateVersion7(), 5m, ""))]);

    private static Requisition New() => Requisition.Create(RequisitionOrigin.System, "MR-2026-001", Data());

    [Fact]
    public void Status_moves_one_step_at_a_time_and_delivered_only_by_issuing_Q3()
    {
        var r = New();

        Assert.Equal(RequisitionStatus.New, r.Status);
        Assert.Equal("Requisition.InvalidStatus", r.ChangeStatus(RequisitionStatus.Ready).Error.Code);
        Assert.Equal("Requisition.InvalidStatus", r.ChangeStatus(RequisitionStatus.Delivered).Error.Code);
        Assert.True(r.ChangeStatus(RequisitionStatus.Preparing).IsSuccess);
        Assert.True(r.ChangeStatus(RequisitionStatus.Ready).IsSuccess);
        Assert.True(r.ChangeStatus(RequisitionStatus.Preparing).IsSuccess);
        Assert.True(r.MarkDelivered(Day).IsSuccess);
        Assert.Equal(Day, r.DeliveredAt);
    }

    [Fact]
    public void Closed_requisitions_do_not_change_Q4_Q5()
    {
        var r = New();
        r.ChangeStatus(RequisitionStatus.Cancelled);

        Assert.Equal("Requisition.Closed", r.ChangeStatus(RequisitionStatus.New).Error.Code);
        Assert.Equal("Requisition.Closed", r.Update(Data(2)).Error.Code);
        Assert.Equal("Requisition.Closed", r.MarkDelivered(Day).Error.Code);

        var ready = New();
        ready.ChangeStatus(RequisitionStatus.Preparing);
        ready.ChangeStatus(RequisitionStatus.Ready);
        Assert.Equal("Requisition.NotEditable", ready.Update(Data()).Error.Code);
    }

    [Fact]
    public void A_requisition_needs_a_requester_lines_and_a_sane_due_date_Q2()
    {
        Assert.Throws<ArgumentException>(() => Requisition.Create(RequisitionOrigin.Paper, "P-1", Data() with { DepartmentId = null }));
        Assert.Throws<ArgumentException>(() => Requisition.Create(RequisitionOrigin.System, "MR-1", Data(lines: 0)));
        Assert.Throws<ArgumentException>(() => Requisition.Create(RequisitionOrigin.System, "MR-1", Data() with { DueDate = Day.AddDays(-1) }));
    }

    [Fact]
    public void Overdue_means_open_and_past_its_due_date_Q8()
    {
        var r = New();

        Assert.False(r.IsOverdueOn(Day.AddDays(3)));
        Assert.True(r.IsOverdueOn(Day.AddDays(4)));
        r.ChangeStatus(RequisitionStatus.Cancelled);
        Assert.False(r.IsOverdueOn(Day.AddDays(4)));
    }

    [Fact]
    public void Consumables_and_node_materials_are_one_entry_per_card_P2_P6()
    {
        var card = Guid.CreateVersion7();
        var op = RoutingOperation.Create(Guid.CreateVersion7(), new OperationPlan(
            10, "لحام", "", OperationLocation.Internal, null, null, 0, "", 0, Day, Day, 1, 0, 0, ""));
        var node = BomNode.CreateRoot(Guid.CreateVersion7(), "X-1", "x", "", Discipline.Other);
        var revision = op.InputsRevision;

        op.SetConsumables([(card, 0.6m)]);

        Assert.Equal(revision + 1, op.InputsRevision);
        Assert.Throws<ArgumentException>(() => op.SetConsumables([(card, 1m), (card, 2m)]));
        Assert.Throws<ArgumentException>(() => node.SetMaterials([(card, 1m), (card, 2m)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => node.SetMaterials([(card, 0m)]));
        Assert.False(op.ConsumablesPosted);
    }
}
