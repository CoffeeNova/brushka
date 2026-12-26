using System.Collections.Concurrent;
using System.IO.Pipelines;
using System.Text;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent.UnitTests.Connection;

// Without an offered connection the service is unavailable. The test plays the service.
internal sealed class FakePipeConnector : IPipeConnector
{
    private readonly ConcurrentQueue<Stream> _offered = new();
    private readonly ConcurrentQueue<string> _pipeNames = new();
    private volatile bool _hangs;

    public IReadOnlyList<string> PipeNames => [.. _pipeNames];

    // Connect waits until it is cancelled.
    public void Hang() => _hangs = true;

    public FakeService Offer()
    {
        var toAgent = new Pipe();
        var toService = new Pipe();
        _offered.Enqueue(new DuplexStream(toAgent.Reader.AsStream(), toService.Writer.AsStream()));
        return new FakeService(new DuplexStream(toService.Reader.AsStream(), toAgent.Writer.AsStream()));
    }

    public async Task<ConnectResult> Connect(string pipeName, CancellationToken cancellationToken)
    {
        _pipeNames.Enqueue(pipeName);
        if (_hangs)
            await Task.Delay(Timeout.Infinite, cancellationToken);

        if (_offered.TryDequeue(out var stream))
            return new ServiceConnected(stream);

        return new ServiceUnavailable();
    }
}

internal sealed class FakeService
{
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly Stream _stream;
    private IAsyncEnumerator<ReadMessageResult<AgentMessage>>? _messages;
    private Task<bool>? _next;

    public FakeService(Stream stream)
    {
        _stream = stream;
    }

    public Task Send(ServiceMessage message) =>
        MessageWriter.Write(_stream, message, ChannelJsonContext.Default.ServiceMessage, CancellationToken.None);

    public async Task SendText(string text) => await _stream.WriteAsync(Encoding.UTF8.GetBytes(text));

    public Task Welcome() => Send(new ServiceWelcome(1));

    // Null when the agent ended the connection.
    public async Task<AgentMessage?> Receive()
    {
        var next = Next();
        var received = await next.WaitAsync(_waitLimit);
        _next = null;
        if (!received)
            return null;

        return _messages!.Current.Value.ShouldBeOfType<MessageReceived<AgentMessage>>().Message;
    }

    // Whether nothing arrives for a short time. A message that arrives later is returned by the next Receive.
    public async Task<bool> IsQuiet()
    {
        var next = Next();
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        return !next.IsCompleted;
    }

    public void Leave() => _stream.Dispose();

    private Task<bool> Next()
    {
        _messages ??= MessageReader
            .ReadAll(_stream, ChannelJsonContext.Default.AgentMessage, CancellationToken.None)
            .GetAsyncEnumerator();
        return _next ??= _messages.MoveNextAsync().AsTask();
    }
}
