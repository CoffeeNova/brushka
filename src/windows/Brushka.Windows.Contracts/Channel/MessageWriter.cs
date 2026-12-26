using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Brushka.Windows.Contracts.Channel;

public static class MessageWriter
{
    public static async Task Write<T>(
        Stream stream,
        T message,
        JsonTypeInfo<T> type,
        CancellationToken cancellationToken
    )
    {
        byte[] line = [.. JsonSerializer.SerializeToUtf8Bytes(message, type), (byte)'\n'];
        await stream.WriteAsync(line, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}
