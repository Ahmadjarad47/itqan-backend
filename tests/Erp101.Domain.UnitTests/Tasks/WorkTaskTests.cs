using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;

namespace Erp101.Domain.UnitTests.Tasks;

public sealed class WorkTaskTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 11, 26);
    private static readonly Guid Manager = Guid.CreateVersion7();
    private static readonly Guid Employee = Guid.CreateVersion7();

    private static TaskPlan Operation(decimal target = 10) =>
        new(WorkTaskKind.Operation, Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), null, null, "", "", Guid.CreateVersion7(), Employee, Today, Today.AddDays(3), "", target);

    private static WorkTask New(TaskPlan? plan = null) => WorkTask.Create("TSK-2026-001", plan ?? Operation(), Manager, Now).Value;

    private static WorkTask Active(decimal target = 10)
    {
        var task = New(Operation(target));
        Assert.True(task.Accept(Employee, Now).IsSuccess);
        Assert.True(task.Start(Employee, Now).IsSuccess);
        return task;
    }

    [Fact]
    public void A_new_task_is_sent_with_one_history_row_T8()
    {
        var task = New();

        Assert.Equal(WorkTaskStatus.Sent, task.Status);
        Assert.False(task.SeenByAssignee);
        var first = Assert.Single(task.History);
        Assert.Equal(WorkTaskStatus.Sent, first.Status);
        Assert.Equal(Manager, first.ById);
    }

    [Fact]
    public void Numbers_continue_after_the_years_highest_T1()
    {
        Assert.Equal("TSK-2026-001", TaskNumbers.Next(2026, []));
        Assert.Equal("TSK-2026-008", TaskNumbers.Next(2026, ["TSK-2026-007", "TSK-2026-003", "TSK-2025-099", "junk"]));
        Assert.Equal("TSK-2027-001", TaskNumbers.Next(2027, ["TSK-2026-007"]));
    }

    [Fact]
    public void Status_moves_only_along_the_allowed_path_T2()
    {
        var task = New();

        Assert.Equal("Task.InvalidStatus", task.Start(Employee, Now).Error.Code);
        Assert.Equal("Task.InvalidStatus", task.Complete(Employee, Now).Error.Code);
        Assert.True(task.Accept(Employee, Now).IsSuccess);
        Assert.Equal("Task.InvalidStatus", task.Accept(Employee, Now).Error.Code);
        Assert.Equal("Task.InvalidStatus", task.Return(TaskRejectReason.Time, "", Employee, Now).Error.Code);
        Assert.True(task.Start(Employee, Now).IsSuccess);
        Assert.True(task.Complete(Employee, Now).IsSuccess);
        Assert.Equal("Task.InvalidStatus", task.Start(Employee, Now).Error.Code);
        Assert.Equal(4, task.History.Count); // sent, accepted, active, completed
        Assert.Equal(100, task.ProgressPercent);
    }

    [Fact]
    public void Returning_needs_a_note_for_other_and_resending_goes_out_again_T4_T5()
    {
        var task = New();

        Assert.Equal("Task.ReturnNoteRequired", task.Return(TaskRejectReason.Other, "  ", Employee, Now).Error.Code);
        Assert.True(task.Return(TaskRejectReason.Department, "", Employee, Now).IsSuccess);
        Assert.Equal(TaskRejectReason.Department, task.RejectReason);
        Assert.Equal("Task.InvalidStatus", task.Accept(Employee, Now).Error.Code);

        var newDepartment = Guid.CreateVersion7();
        var newAssignee = Guid.CreateVersion7();
        Assert.True(task.Resend(newDepartment, newAssignee, "", Manager, Now).IsSuccess);
        Assert.Equal(WorkTaskStatus.Sent, task.Status);
        Assert.Equal(newAssignee, task.AssigneeId);
        Assert.Equal(newDepartment, task.DepartmentId);
        Assert.Null(task.RejectReason);
        Assert.False(task.SeenByAssignee);
        Assert.Equal("Task.InvalidStatus", task.Resend(newDepartment, newAssignee, "", Manager, Now).Error.Code);
    }

    [Fact]
    public void Progress_is_logged_only_while_active_and_computes_the_percent_T6()
    {
        var task = New(Operation(10));
        Assert.Equal("Task.NotActive", task.LogProgress(2, true, "", Now).Error.Code);

        task.Accept(Employee, Now);
        task.Start(Employee, Now);
        Assert.True(task.LogProgress(2, true, "أول دفعة", Now).IsSuccess);
        Assert.True(task.LogProgress(3, false, "", Now).IsSuccess);

        Assert.Equal(5, task.CompletedQuantity);
        Assert.Equal(50, task.ProgressPercent);
        Assert.True(task.LogProgress(20, true, "", Now).IsSuccess);
        Assert.Equal(100, task.ProgressPercent); // capped
        Assert.Equal(3, task.Progress.Count);
    }

    [Fact]
    public void A_negative_progress_quantity_is_refused()
    {
        var task = Active();

        Assert.Throws<ArgumentOutOfRangeException>(() => task.LogProgress(-1, true, "", Now));
    }

    [Fact]
    public void The_shape_of_the_links_must_match_the_kind_T3()
    {
        var node = Guid.CreateVersion7();
        var dept = Guid.CreateVersion7();
        TaskPlan Plan(WorkTaskKind kind, Guid? nodeId, Guid? operationId, Guid? purchaseId, PurchaseStageKey? stage, string title, DateOnly? end = null, decimal target = 1) =>
            new(kind, null, nodeId, operationId, purchaseId, stage, title, "", dept, Employee, Today, end ?? Today, "", target);

        Assert.True(WorkTask.Create("TSK-1", Plan(WorkTaskKind.Custom, null, null, null, null, "جرد"), Manager, Now).IsSuccess);
        Assert.True(WorkTask.Create("TSK-1", Plan(WorkTaskKind.Purchase, node, null, Guid.CreateVersion7(), PurchaseStageKey.RfqSent, ""), Manager, Now).IsSuccess);
        Assert.Equal("Task.TitleRequired", WorkTask.Create("TSK-1", Plan(WorkTaskKind.Custom, null, null, null, null, " "), Manager, Now).Error.Code);
        Assert.Equal("Task.InvalidLinks", WorkTask.Create("TSK-1", Plan(WorkTaskKind.Operation, node, null, null, null, ""), Manager, Now).Error.Code);
        Assert.Equal("Task.InvalidLinks", WorkTask.Create("TSK-1", Plan(WorkTaskKind.Purchase, node, null, null, null, ""), Manager, Now).Error.Code);
        Assert.Equal("Task.InvalidLinks", WorkTask.Create("TSK-1", Plan(WorkTaskKind.Custom, null, Guid.CreateVersion7(), null, null, "x"), Manager, Now).Error.Code);
        Assert.Equal("Task.InvalidDates", WorkTask.Create("TSK-1", Plan(WorkTaskKind.Custom, null, null, null, null, "x", Today.AddDays(-1)), Manager, Now).Error.Code);
        Assert.Equal("Task.InvalidLinks", WorkTask.Create("TSK-1", Plan(WorkTaskKind.Custom, null, null, null, null, "x", target: 0), Manager, Now).Error.Code);
    }

    [Fact]
    public void A_custom_task_keeps_its_title_and_the_others_derive_theirs()
    {
        var custom = New(new TaskPlan(WorkTaskKind.Custom, null, null, null, null, null, "  جرد الأدوات ", "", Guid.CreateVersion7(), Employee, Today, Today, "", 1));
        var operation = New(Operation() with { Title = "ignored" });

        Assert.Equal("جرد الأدوات", custom.Title);
        Assert.Equal(string.Empty, operation.Title);
    }

    [Fact]
    public void Only_a_sent_unseen_task_can_be_deleted_T10()
    {
        var task = New();
        Assert.True(task.EnsureDeletable().IsSuccess);

        task.MarkSeen();
        Assert.Equal("Task.Started", task.EnsureDeletable().Error.Code);

        var accepted = New();
        accepted.Accept(Employee, Now);
        Assert.Equal("Task.Started", accepted.EnsureDeletable().Error.Code);
    }

    [Fact]
    public void Overdue_means_not_completed_and_past_its_end()
    {
        var task = Active();

        Assert.False(task.IsOverdueOn(Today));
        Assert.True(task.IsOverdueOn(Today.AddDays(4)));
        task.Complete(Employee, Now);
        Assert.False(task.IsOverdueOn(Today.AddDays(40)));
    }

    [Fact]
    public void Every_change_bumps_the_revision_so_the_etag_covers_children()
    {
        var task = Active();
        var before = task.Revision;

        task.LogProgress(1, true, "", Now);
        task.SetArchived(true);

        Assert.Equal(before + 2, task.Revision);
        Assert.True(task.Archived);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("مرحبا", true)]
    public void Chat_text_is_required_and_trimmed_T9(string text, bool ok)
    {
        var posted = TaskMessage.Post(Guid.CreateVersion7(), Employee, Now, text);

        Assert.Equal(ok, posted.IsSuccess);
        if (ok)
        {
            Assert.Equal(text.Trim(), posted.Value.Text);
        }
    }

    [Fact]
    public void Chat_text_over_the_limit_is_refused_T9()
    {
        Assert.True(TaskMessage.Post(Guid.CreateVersion7(), Employee, Now, new string('x', TaskMessage.TextMaxLength)).IsSuccess);
        Assert.Equal("Task.MessageInvalid", TaskMessage.Post(Guid.CreateVersion7(), Employee, Now, new string('x', TaskMessage.TextMaxLength + 1)).Error.Code);
    }

    [Fact]
    public void A_read_marker_only_moves_forward()
    {
        var read = new TaskChatRead(Guid.CreateVersion7(), Employee, Now);

        read.MarkReadAt(Now.AddMinutes(-5));
        Assert.Equal(Now, read.ReadAt);
        read.MarkReadAt(Now.AddMinutes(5));
        Assert.Equal(Now.AddMinutes(5), read.ReadAt);
    }
}
