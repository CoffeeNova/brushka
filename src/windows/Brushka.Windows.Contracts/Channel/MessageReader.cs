using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Text.Unicode;

namespace Brushka.Windows.Contracts.Channel;

public static class MessageReader
{
    private const byte LineEnd = (byte)'\n';

    /// <summary>
    /// Ends at the end of the stream, on <see cref="IOException"/>, and after the first invalid message.
    /// </summary>
    public static async IAsyncEnumerable<ReadMessageResult<T>> ReadAll<T>(
        Stream stream,
        JsonTypeInfo<T> type,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        // One line of the maximum length and its end: a full buffer without a line end is too long.
        var buffer = new byte[ChannelProtocol.MaxLineBytes + 1];
        var filled = 0;
        while (await Read(stream, buffer.AsMemory(filled), cancellationToken) is var read and > 0)
        {
            filled += read;
            var consumed = 0;
            foreach (var (result, next) in ParseLines(buffer, filled, type))
            {
                yield return result;
                if (result is InvalidMessageError)
                    yield break;

                consumed = next;
            }

            filled -= consumed;
            buffer.AsSpan(consumed, filled).CopyTo(buffer);
        }
    }

    // Each complete line with the position after it.
    private static IEnumerable<(ReadMessageResult<T> Result, int Next)> ParseLines<T>(
        byte[] buffer,
        int filled,
        JsonTypeInfo<T> type
    )
    {
        var start = 0;
        while (Array.IndexOf(buffer, LineEnd, start, filled - start) is var end and >= 0)
        {
            yield return (Parse(buffer.AsSpan(start..end), type), end + 1);
            start = end + 1;
        }

        if (start == 0 && filled == buffer.Length)
            yield return (new InvalidMessageError(MessageProblem.TooLong), filled);
    }

    private static async ValueTask<int> Read(Stream stream, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await stream.ReadAsync(buffer, cancellationToken);
        }
        catch (IOException)
        {
            // Nothing is lost: a broken connection ends the messages, as a closed one does.
            return 0;
        }
    }

    private static ReadMessageResult<T> Parse<T>(ReadOnlySpan<byte> line, JsonTypeInfo<T> type)
    {
        // The serializer does not check the encoding of values it skips.
        if (!Utf8.IsValid(line))
            return Malformed<T>();

        try
        {
            if (JsonSerializer.Deserialize(line, type) is { } message)
                return new MessageReceived<T>(message);

            return Malformed<T>();
        }
        // NotSupportedException: the type property is missing.
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return Malformed<T>();
        }
    }

    private static ReadMessageResult<T> Malformed<T>() => new InvalidMessageError(MessageProblem.Malformed);
}
