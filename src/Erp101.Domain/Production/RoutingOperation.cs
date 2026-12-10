using System.Text.Json;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Domain.Production;

/// <summary>
/// One step of a make component's manufacturing route (10, 20, 30…). Each operation has its own version (ETag);
/// its inputs belong to it and bump <see cref="InputsRevision"/>, so the version changes with them.
/// </summary>
public sealed class RoutingOperation : AuditableEntity, ICustomizable
{
    public const int NameMaxLength = 200;
    public const int TextMaxLength = 2000;
    public const int SubcontractorMaxLength = 200;
    public const int SequenceStep = 10;

    /// <summary>The most inputs, and the most consumables, of one operation.</summary>
    public const int MaxItems = 100;

    /// <summary>R9: operations sent back for rework keep at most this much progress.</summary>
    public const decimal ReworkProgressCap = 50;

    private readonly List<OperationInput> _inputs = [];
    private readonly List<OperationConsumable> _consumables = [];

    private RoutingOperation() { }

    private RoutingOperation(Guid id) : base(id) { }

    /// <summary>Custom field values keyed by definition id (spec 08).</summary>
    public IReadOnlyDictionary<string, JsonElement> CustomFields { get; private set; } = CustomFieldValues.None;

    public void SetCustomFields(IReadOnlyDictionary<string, JsonElement> values) => CustomFields = values;

    public Guid NodeId { get; private set; }

    public int Sequence { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public OperationLocation Location { get; private set; }

    /// <summary>For operations on the factory floor.</summary>
    public Guid? WorkstationId { get; private set; }

    /// <summary>Executing department, for operations done inside the company.</summary>
    public Guid? DepartmentId { get; private set; }

    /// <summary>Hourly labour rate for in-company operations.</summary>
    public decimal CompanyHourlyRate { get; private set; }

    /// <summary>Spec 12, L7: by the hour, or one amount per unit (internal operations).</summary>
    public OperationCostMode CostMode { get; private set; }

    /// <summary>Spec 12, L7b: everything in one amount per unit; used when <see cref="CostMode"/> is lump.</summary>
    public decimal LumpUnitCost { get; private set; }

    /// <summary>Spec 12, L4, L5: the machine's hourly price recorded on this operation.</summary>
    public decimal MachineHourlyRate { get; private set; }

    /// <summary>Spec 12, L7: the operator's hourly wage.</summary>
    public decimal WorkerHourlyRate { get; private set; }

    /// <summary>Spec 12, L10: the group this operation is priced in, or null.</summary>
    public Guid? GroupId { get; private set; }

    public string Subcontractor { get; private set; } = string.Empty;

    /// <summary>Cost per unit for subcontracted operations.</summary>
    public decimal ExternalUnitCost { get; private set; }

    public DateOnly EarliestStart { get; private set; }

    public DateOnly LatestFinish { get; private set; }

    public decimal PlannedHours { get; private set; }

    public decimal ActualHours { get; private set; }

    public decimal SetupMinutes { get; private set; }

    public decimal RunMinutesPerUnit { get; private set; }

    public string Instructions { get; private set; } = string.Empty;

    public ProgressMode ProgressMode { get; private set; }

    public decimal ProgressPercent { get; private set; }

    public decimal CompletedQuantity { get; private set; }

    public bool Completed { get; private set; }

    public DateOnly? ActualFinish { get; private set; }

    public bool OnTime { get; private set; } = true;

    public string DelayReason { get; private set; } = string.Empty;

    public QcStatus QcStatus { get; private set; }

    public string QcNote { get; private set; } = string.Empty;

    /// <summary>Sequence the work went back to after a quality rejection.</summary>
    public int? ReworkSequence { get; private set; }

    /// <summary>Incremented whenever the inputs change, so the operation's version (ETag) changes with them.</summary>
    public int InputsRevision { get; private set; }

    public IReadOnlyCollection<OperationInput> Inputs => _inputs.AsReadOnly();

    /// <summary>Consumables per produced unit (spec 05b); deducted from stock once, on completion.</summary>
    public IReadOnlyCollection<OperationConsumable> Consumables => _consumables.AsReadOnly();

    /// <summary>Spec 05b, P3: true once the consumables were taken from stock; never again for this operation.</summary>
    public bool ConsumablesPosted { get; private set; }

    /// <summary>Spec 05b, P2: one entry per card. The card kinds are checked by the handler.</summary>
    public void SetConsumables(IEnumerable<(Guid MaterialId, decimal Quantity)> consumables)
    {
        var replacement = consumables.Select(c => new OperationConsumable(Id, c.MaterialId, c.Quantity)).ToList();
        if (replacement.Select(c => c.MaterialId).Distinct().Count() != replacement.Count)
        {
            throw new ArgumentException("A consumable appears more than once.", nameof(consumables));
        }

        _consumables.Clear();
        _consumables.AddRange(replacement);
        InputsRevision++;
    }

    /// <summary>Spec 05b, P3: the consumables were deducted (or, in the demo seed, are taken as already deducted).</summary>
    public void MarkConsumablesPosted() => ConsumablesPosted = true;

    /// <summary>Spec 19, T4: the planning data, to make the same plan on a copy of the route.</summary>
    public OperationPlan ToPlan() => new(
        Sequence, Name, Description, Location, WorkstationId, DepartmentId, CompanyHourlyRate, Subcontractor, ExternalUnitCost,
        EarliestStart, LatestFinish, PlannedHours, SetupMinutes, RunMinutesPerUnit, Instructions, CostMode, LumpUnitCost,
        MachineHourlyRate, WorkerHourlyRate);

    /// <summary>R14: not completed and past its latest finish.</summary>
    public bool IsLateOn(DateOnly today) => !Completed && LatestFinish < today;

    /// <summary><paramref name="id"/> is only given by the seed.</summary>
    public static RoutingOperation Create(Guid nodeId, OperationPlan plan, Guid? id = null)
    {
        var operation = id is { } fixedId ? new RoutingOperation(fixedId) : new RoutingOperation();
        operation.NodeId = nodeId;
        operation.UpdatePlan(plan);
        return operation;
    }

    /// <summary>R2–R4. References (workstation, department) are checked by the handler.</summary>
    public void UpdatePlan(OperationPlan plan)
    {
        if (plan.Sequence < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(plan), "Sequence must be at least 1.");
        }

        if (plan.EarliestStart > plan.LatestFinish)
        {
            throw new ArgumentOutOfRangeException(nameof(plan), "Earliest start must not be after latest finish.");
        }

        if (plan.CompanyHourlyRate < 0 || plan.LumpUnitCost < 0 || plan.MachineHourlyRate < 0 || plan.WorkerHourlyRate < 0 || plan.ExternalUnitCost < 0 || plan.PlannedHours < 0 || plan.SetupMinutes < 0 || plan.RunMinutesPerUnit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(plan), "Hours, minutes and costs cannot be negative.");
        }

        Sequence = plan.Sequence;
        Name = plan.Name.Trim();
        Description = plan.Description.Trim();
        Location = plan.Location;
        WorkstationId = plan.WorkstationId;
        DepartmentId = plan.DepartmentId;
        CompanyHourlyRate = plan.CompanyHourlyRate;
        CostMode = plan.CostMode;
        LumpUnitCost = plan.LumpUnitCost;
        MachineHourlyRate = plan.MachineHourlyRate;
        WorkerHourlyRate = plan.WorkerHourlyRate;
        Subcontractor = plan.Subcontractor.Trim();
        ExternalUnitCost = plan.ExternalUnitCost;
        EarliestStart = plan.EarliestStart;
        LatestFinish = plan.LatestFinish;
        PlannedHours = plan.PlannedHours;
        SetupMinutes = plan.SetupMinutes;
        RunMinutesPerUnit = plan.RunMinutesPerUnit;
        Instructions = plan.Instructions.Trim();
    }

    /// <summary>Replaces all inputs. R10 (which components and operations are allowed) is checked by the handler.</summary>
    public void SetInputs(IEnumerable<(OperationInputKind Kind, Guid RefId, decimal Quantity)> inputs)
    {
        var replacement = inputs.Select(i => new OperationInput(Id, i.Kind, i.RefId, i.Quantity)).ToList(); // validates before touching the list
        _inputs.Clear();
        _inputs.AddRange(replacement);
        InputsRevision++;
    }

    /// <summary>Drops inputs pointing at deleted components or operations. True when something was removed.</summary>
    public bool RemoveInputsReferencing(IReadOnlySet<Guid> deletedIds)
    {
        if (_inputs.RemoveAll(i => deletedIds.Contains(i.RefId)) == 0)
        {
            return false;
        }

        InputsRevision++;
        return true;
    }

    /// <summary>Back on time clears the delay reason (as the front end).</summary>
    public void UpdateProgress(ProgressMode mode, decimal percent, decimal completedQuantity, decimal actualHours, bool onTime, string delayReason)
    {
        if (percent is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percent), "Progress must be between 0 and 100.");
        }

        if (completedQuantity < 0 || actualHours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(completedQuantity), "Quantities and hours cannot be negative.");
        }

        ProgressMode = mode;
        ProgressPercent = percent;
        CompletedQuantity = completedQuantity;
        ActualHours = actualHours;
        OnTime = onTime;
        DelayReason = onTime ? string.Empty : delayReason.Trim();
    }

    /// <summary>Spec 07, T6: a task's progress raises the operation's, never lowers it; a completed operation is left alone.</summary>
    public void RaiseProgress(decimal percent)
    {
        if (!Completed)
        {
            ProgressPercent = Math.Max(ProgressPercent, Math.Clamp(Math.Round(percent), 0, 100));
        }
    }

    /// <summary>
    /// R7: completing sets progress to 100% and the actual finish (given, else the existing one, else today); the
    /// operation is on time when it finished by its latest finish. Undoing clears the actual finish.
    /// </summary>
    public void SetCompleted(bool completed, DateOnly? actualFinish, DateOnly today)
    {
        if (!completed)
        {
            Completed = false;
            ActualFinish = null;
            return;
        }

        Completed = true;
        ProgressPercent = 100;
        ActualFinish = actualFinish ?? ActualFinish ?? today;
        OnTime = ActualFinish <= LatestFinish;
    }

    /// <summary>Spec 12, L10, L13: puts the operation in a group, or takes it out (null).</summary>
    public void SetGroup(Guid? groupId) => GroupId = groupId;

    /// <summary>R8.</summary>
    public void PassQuality()
    {
        QcStatus = QcStatus.Passed;
        ReworkSequence = null;
    }

    /// <summary>R9, this operation's side: rejected, not completed, remembering where the work went back to.</summary>
    public void RejectQuality(int reworkSequence, string note)
    {
        QcStatus = QcStatus.Rejected;
        QcNote = note.Trim();
        ReworkSequence = reworkSequence;
        Completed = false;
        ActualFinish = null;
    }

    /// <summary>R9, the other operations from the rework target on: not completed, progress capped at 50%.</summary>
    public void SendBackForRework()
    {
        Completed = false;
        ActualFinish = null;
        ProgressPercent = Math.Min(ProgressPercent, ReworkProgressCap);
    }
}
