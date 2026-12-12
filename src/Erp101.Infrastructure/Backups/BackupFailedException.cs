namespace Erp101.Infrastructure.Backups;

/// <summary>A backup or restore step failed for a reason worth telling the administrator; the message is kept in the manifest or the outcome.</summary>
internal sealed class BackupFailedException : Exception
{
    public BackupFailedException(string message) : base(message)
    {
    }

    public BackupFailedException(string message, Exception inner) : base(message, inner)
    {
    }
}
