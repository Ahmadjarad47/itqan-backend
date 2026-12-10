namespace Erp101.Infrastructure.Storage;

/// <summary>What one <see cref="DwgPreviewProcessor.ProcessNextAsync"/> call did, so the worker knows how long to wait.</summary>
public enum DwgPreviewOutcome
{
    /// <summary>No file waited for a copy.</summary>
    Idle = 0,

    /// <summary>One file was finished, ready or failed; there may be more.</summary>
    Processed = 1,

    /// <summary>The object store could not be reached; the file stays pending for a later try.</summary>
    StorageUnavailable = 2,
}
