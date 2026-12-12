namespace Erp101.Domain.Backups;

/// <summary>B4: the space a backup is expected to need before it starts.</summary>
public static class BackupDiskEstimate
{
    /// <summary>Database size + bucket size + 10 %.</summary>
    public static long RequiredBytes(long databaseBytes, long fileBytes)
    {
        var raw = Math.Max(0, databaseBytes) + Math.Max(0, fileBytes);
        return raw + (raw / 10) + (raw % 10 == 0 ? 0 : 1);
    }

    public static bool Fits(long databaseBytes, long fileBytes, long freeBytes) => RequiredBytes(databaseBytes, fileBytes) <= freeBytes;
}
