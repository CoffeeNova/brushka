using System.IO.Pipelines;
using System.Text;
using System.Threading.Channels;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.UnitTests.Agents;

// The test plays the agent over the connections it opens.
internal sealed class FakeAgentPipe : IAgentPipe
{
    private readonly Channel<AgentConnection> _connections = Channel.CreateUnbounded<AgentConnection>();
    private Stream? _current;

    public bool IsDisposed { get; private set; }

    public FakeAgent Connect(int processId)
    {
        var toService = new Pipe();
        var toAgent = new Pipe();
        var service = new DuplexStream(toService.Reader.AsStream(), toAgent.Writer.AsStream());
        _connections.Writer.TryWrite(new AgentConnection(service, processId));
        return new FakeAgent(new DuplexStream(toAgent.Reader.AsStream(), toService.Writer.AsStream()));
    }

    public async Task<AgentConnection> Accept(CancellationToken cancellationToken)
    {
        var connection = await _connections.Reader.ReadAsync(cancellationToken);
        _current = connection.Stream;
        return connection;
    }

    public void Disconnect() => _current?.Dispose();

    public void Dispose()
    {
        IsDisposed = true;
        Disconnect();
    }
}

internal sealed class FakeAgent
{
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly Stream _stream;
    private IAsyncEnumerator<ReadMessageResult<ServiceMessage>>? _messages;

    public FakeAgent(Stream stream)
    {
        _stream = stream;
    }

    public Task Send(AgentMessage message) =>
        MessageWriter.Write(_stream, message, ChannelJsonContext.Default.AgentMessage, CancellationToken.None);

    public async Task SendText(string text) => await _stream.WriteAsync(Encoding.UTF8.GetBytes(text));

    // Null when the service ended the connection.
    public async Task<ServiceMessage?> Receive()
    {
        _messages ??= MessageReader
            .ReadAll(_stream, ChannelJsonContext.Default.ServiceMessage, CancellationToken.None)
            .GetAsyncEnumerator();
        if (!await _messages.MoveNextAsync().AsTask().WaitAsync(_waitLimit))
            return null;

        return _messages.Current.Value.ShouldBeOfType<MessageReceived<ServiceMessage>>().Message;
    }

    public void Leave() => _stream.Dispose();
}
