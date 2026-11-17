using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>
/// One physical unit of a model (e.g. ATL-200.2-1). Part of the <see cref="ProjectModel"/> aggregate:
/// it is only changed through its model, under the model's ETag.
/// </summary>
public sealed class SerialUnit : AuditableEntity
{
    public const int NoteMaxLength = 300;

    private SerialUnit() { }

    internal SerialUnit(Guid modelId, string modelCode, int number)
    {
        ModelId = modelId;
        Number = number;
        Serial = $"{modelCode}-{number}";
        Status = SerialUnitStatus.Planned;
    }

    public Guid ModelId { get; private set; }

    /// <summary>The running number after the model code (1, 2, 3…).</summary>
    public int Number { get; private set; }

    /// <summary>Unique everywhere and never renamed, even if the model code changes later (P9).</summary>
    public string Serial { get; private set; } = string.Empty;

    public SerialUnitStatus Status { get; private set; }

    public string Note { get; private set; } = string.Empty;

    internal void Update(SerialUnitStatus status, string note)
    {
        Status = status;
        Note = note.Trim();
    }
}
