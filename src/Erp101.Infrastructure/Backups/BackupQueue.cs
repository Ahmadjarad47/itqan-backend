using System.Threading.Channels;

namespace Erp101.Infrastructure.Backups;

/// <summary>The jobs between the request that starts them and <see cref="BackupWorker"/>. Never more than one: the lock lets one operation in at a time.</summary>
internal sealed class BackupQueue
{
    private readonly Channel<BackupJob> _channel = Channel.CreateUnbounded<BackupJob>(new UnboundedChannelOptions { SingleReader = true });

    public void Enqueue(BackupJob job) => _channel.Writer.TryWrite(job);

    public IAsyncEnumerable<BackupJob> ReadAllAsync(CancellationToken cancellationToken) => _channel.Reader.ReadAllAsync(cancellationToken);
}
