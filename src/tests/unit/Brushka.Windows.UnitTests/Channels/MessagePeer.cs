using System.IO.Pipelines;
using System.Text;
using System.Text.Json.Serialization.Metadata;
using Brushka.Windows.Contracts.Channel;
using NSubstitute.Core;
using NSubstitute.Extensions;

namespace Brushka.Windows.UnitTests.Channels;

// The test's end of an in-memory connection. The code under test gets the other end, Stream.
// Brushka.Windows.Agent.UnitTests compiles this file too.
internal sealed class MessagePeer<TSent, TReceived>
    where TReceived : class
{
    private readonly Pipe _toCode = new();
    private readonly Pipe _toTest = new();
    private readonly JsonTypeInfo<TSent> _sentType;
    private readonly IAsyncEnumerator<ReadMessageResult<TReceived>> _received;
    private int _writes;

    public MessagePeer(JsonTypeInfo<TSent> sentType, JsonTypeInfo<TReceived> receivedType)
    {
        _sentType = sentType;
        _received = MessageReader
            .ReadAll(_toTest.Reader.AsStream(), receivedType, CancellationToken.None)
            .GetAsyncEnumerator();
        ConnectStream(_toCode.Reader.AsStream(), _toTest.Writer.AsStream());
    }

    public Stream Stream { get; } = Substitute.ForPartsOf<Stream>();

    public Task Send(TSent message) =>
        MessageWriter.Write(_toCode.Writer.AsStream(), message, _sentType, CancellationToken.None);

    public async Task SendText(string text) => await _toCode.Writer.WriteAsync(Encoding.UTF8.GetBytes(text));

    // Null when the code under test ended the connection.
    public async Task<TReceived?> Receive()
    {
        if (!await _received.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5)))
            return null;

        return _received.Current.Value.ShouldBeOfType<MessageReceived<TReceived>>().Message;
    }

    public void Leave()
    {
        _toCode.Writer.Complete();
        _toTest.Reader.Complete();
    }

    // Stream itself turns the Memory overloads into these.
    private void ConnectStream(Stream input, Stream output)
    {
        Stream
            .Configure()
            .ReadAsync(default!, default, default, default)
            .ReturnsForAnyArgs(call => input.ReadAsync(Buffer(call), call.Arg<CancellationToken>()).AsTask());
        Stream
            .Configure()
            .WriteAsync(default!, default, default, default)
            .ReturnsForAnyArgs(call => WriteAlone(output, Buffer(call), call.Arg<CancellationToken>()));
        Stream
            .When(stream => stream.Close())
            .Do(_ =>
            {
                input.Dispose();
                output.Dispose();
            });
    }

    // Takes a moment, and fails when another write is not finished: a real pipe could mix the two messages.
    private async Task WriteAlone(Stream output, ReadOnlyMemory<byte> line, CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _writes) > 1)
            throw new InvalidOperationException("Two messages were written at the same time.");

        await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        await output.WriteAsync(line, cancellationToken);
        Interlocked.Decrement(ref _writes);
    }

    private static Memory<byte> Buffer(CallInfo call) =>
        call.Arg<byte[]>().AsMemory(call.ArgAt<int>(1), call.ArgAt<int>(2));
}
