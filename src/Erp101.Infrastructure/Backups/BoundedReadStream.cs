namespace Erp101.Infrastructure.Backups;

/// <summary>
/// Gives a forward-only object stream the length the listing reported, which a tar entry needs before its bytes. An object that turns out
/// shorter or longer than listed (it was replaced while the backup ran) fails the backup instead of writing a damaged entry.
/// </summary>
internal sealed class BoundedReadStream(Stream inner, long length, string key) : Stream
{
    private long _position;

    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => false;

    public override long Length => length;

    public override long Position
    {
        get => _position;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var wanted = (int)Math.Min(buffer.Length, length - _position);
        if (wanted == 0)
        {
            if (inner.ReadByte() >= 0)
            {
                throw Changed();
            }

            return 0;
        }

        var read = inner.Read(buffer[..wanted]);
        return Advance(read);
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var wanted = (int)Math.Min(buffer.Length, length - _position);
        if (wanted == 0)
        {
            var extra = new byte[1];
            if (await inner.ReadAsync(extra, cancellationToken) > 0)
            {
                throw Changed();
            }

            return 0;
        }

        var read = await inner.ReadAsync(buffer[..wanted], cancellationToken);
        return Advance(read);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }

        base.Dispose(disposing);
    }

    private int Advance(int read)
    {
        if (read == 0)
        {
            throw Changed();
        }

        _position += read;
        return read;
    }

    private BackupFailedException Changed() => new($"تغيّر الملف \"{key}\" أثناء النسخ الاحتياطي. أعد المحاولة.");
}
