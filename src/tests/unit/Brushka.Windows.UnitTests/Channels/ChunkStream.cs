namespace Brushka.Windows.UnitTests.Channels;

// Returns the given chunks one per read, then the end of the stream or the given failure.
internal sealed class ChunkStream : MemoryStream
{
    private readonly Queue<byte[]> _chunks;
    private readonly Exception? _end;

    public ChunkStream(IEnumerable<byte[]> chunks, Exception? end = null)
    {
        _chunks = new Queue<byte[]>(chunks);
        _end = end;
    }

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_chunks.TryDequeue(out var chunk))
            return _end is null ? new ValueTask<int>(0) : ValueTask.FromException<int>(_end);

        var count = Math.Min(chunk.Length, buffer.Length);
        chunk.AsSpan(0, count).CopyTo(buffer.Span);
        if (count < chunk.Length)
            PutBack(chunk[count..]);

        return new ValueTask<int>(count);
    }

    private void PutBack(byte[] rest)
    {
        byte[][] later = [.. _chunks];
        _chunks.Clear();
        _chunks.Enqueue(rest);
        foreach (var chunk in later)
            _chunks.Enqueue(chunk);
    }
}
