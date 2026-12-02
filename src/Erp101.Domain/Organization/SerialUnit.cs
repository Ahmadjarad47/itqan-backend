using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>
/// One physical unit of a model (e.g. A104_3). Part of the <see cref="ProjectModel"/> aggregate:
/// it is only changed through its model, under the model's ETag.
/// </summary>
public sealed class SerialUnit : AuditableEntity
{
    public const int NoteMaxLength = 300;

    private SerialUnit() { }

    internal SerialUnit(Guid modelId, string serial, int number, SerialUnitStatus status, Guid? productionOrderId)
    {
        ModelId = modelId;
        Number = number;
        Serial = serial;
        Status = status;
        ProductionOrderId = productionOrderId;
    }

    public Guid ModelId { get; private set; }

    /// <summary>
    /// The running number of the project (spec 13, C15): new units continue after the highest number in the whole project. Units made
    /// before that were numbered inside their model and keep their number.
    /// </summary>
    public int Number { get; private set; }

    /// <summary>Unique everywhere and never renamed, even if the model code changes later (P9). New ones are <c>&lt;project code&gt;_&lt;number&gt;</c>.</summary>
    public string Serial { get; private set; } = string.Empty;

    public SerialUnitStatus Status { get; private set; }

    public string Note { get; private set; } = string.Empty;

    /// <summary>The order that made this unit (spec 13, C25). Null for units added by hand.</summary>
    public Guid? ProductionOrderId { get; private set; }

    internal void Update(SerialUnitStatus status, string note)
    {
        Status = status;
        Note = note.Trim();
    }
}
