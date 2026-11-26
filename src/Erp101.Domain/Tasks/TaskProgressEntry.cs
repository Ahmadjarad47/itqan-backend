using Erp101.Domain.Common;

namespace Erp101.Domain.Tasks;

/// <summary>One logged batch of work. Part of its <see cref="WorkTask"/>.</summary>
public sealed class TaskProgressEntry : Entity
{
    public const int NoteMaxLength = 500;

    private TaskProgressEntry() { }

    internal TaskProgressEntry(Guid taskId, DateTimeOffset at, decimal completedQuantity, bool qualityOk, string note)
    {
        if (completedQuantity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(completedQuantity), "Completed quantity cannot be negative.");
        }

        TaskId = taskId;
        At = at;
        CompletedQuantity = completedQuantity;
        QualityOk = qualityOk;
        Note = note.Trim();
    }

    public Guid TaskId { get; private set; }

    public DateTimeOffset At { get; private set; }

    public decimal CompletedQuantity { get; private set; }

    public bool QualityOk { get; private set; }

    public string Note { get; private set; } = string.Empty;
}
