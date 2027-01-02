using System.Collections.Concurrent;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.Threading;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.UnitTests.Agents;
using Brushka.Windows.UnitTests.Channels;

namespace Brushka.Windows.Agent.UnitTests.Connection;

// The real ServiceLink. Only its ports are substituted, and the test plays the service.
internal sealed class LinkFixture : IAsyncDisposable
{
    public const string PipeName = "test-pipe";

    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly CancellationTokenSource _cancellation = new();
    private readonly ConcurrentQueue<Stream> _offered = new();
    private readonly TaskCompletionSource _uiReached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _uiReleased = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ServiceLink _link;
    private volatile Task _uiThread = Task.CompletedTask;

    public LinkFixture()
    {
        Connector.Connect(default!, default).ReturnsForAnyArgs(_ => NextConnection());
        Dispatcher.WhenForAnyArgs(ui => ui.Post(default!)).Do(call => Post(call.Arg<Action>()));
        Dispatcher.Run(default!, default).ReturnsForAnyArgs(call => WaitForUi(call.Arg<CancellationToken>()));
        _link = new ServiceLink(Connector, State, Dispatcher, Time);
    }

    public IPipeConnector Connector { get; } = Substitute.For<IPipeConnector>();

    public IUiDispatcher Dispatcher { get; } = Substitute.For<IUiDispatcher>();

    public AgentState State { get; } = new();

    public RecordingTimeProvider Time { get; } = new();

    public Task<LinkEnd> Running { get; private set; } = Task.FromResult(LinkEnd.Stopped);

    public void Start() => Running = _link.Run(PipeName, _cancellation.Token);

    public void StartPairing() => _link.StartPairing();

    public void ConfirmOverlay() => _link.ConfirmOverlay();

    public Task Cancel() => _cancellation.CancelAsync();

    public Task<LinkEnd> End() => Running.WaitAsync(_waitLimit);

    // Without an offered connection the service is unavailable.
    public MessagePeer<ServiceMessage, AgentMessage> Offer()
    {
        var context = ChannelJsonContext.Default;
        var service = new MessagePeer<ServiceMessage, AgentMessage>(context.ServiceMessage, context.AgentMessage);
        _offered.Enqueue(service.Stream);
        return service;
    }

    // Offers a connection, starts the link, and greets it.
    public async Task<MessagePeer<ServiceMessage, AgentMessage>> Greet()
    {
        var service = Offer();
        Start();
        await Welcome(service);
        return service;
    }

    public static async Task Welcome(MessagePeer<ServiceMessage, AgentMessage> service)
    {
        var hello = await service.Receive();
        hello.ShouldBe(new AgentHello(1));
        await service.Send(new ServiceWelcome(1));
        var heartbeat = await service.Receive();
        heartbeat.ShouldBe(new AgentHeartbeat());
    }

    // From now on the UI thread runs nothing.
    public void BlockUi() => _uiThread = _uiReleased.Task;

    public void ReleaseUi() => _uiReleased.SetResult();

    // Waits until the link has asked the blocked UI thread for something.
    public Task WaitForBlockedCall() => _uiReached.Task.WaitAsync(_waitLimit);

    // Lets the next timer of this length pass.
    public async Task Pass(int seconds)
    {
        var due = TimeSpan.FromSeconds(seconds);
        TimeSpan next;
        do next = await Time.WaitForDelay(CancellationToken.None);
        while (next != due);

        Time.Advance(due);
    }

    public static async Task Until(Func<bool> condition)
    {
        using var limit = new CancellationTokenSource(_waitLimit);
        while (!condition())
            await Task.Delay(TimeSpan.FromMilliseconds(5), limit.Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync();
        // A failed link has been asserted by its test.
        if (!Running.IsFaulted)
            await End();
        _cancellation.Dispose();
    }

    private ConnectResult NextConnection()
    {
        if (_offered.TryDequeue(out var stream))
            return new ServiceConnected(stream);

        return new ServiceUnavailableError();
    }

    private void Post(Action action)
    {
        if (_uiThread.IsCompleted)
            action();
        else
            _uiReached.TrySetResult();
    }

    private Task WaitForUi(CancellationToken cancellationToken)
    {
        if (!_uiThread.IsCompleted)
            _uiReached.TrySetResult();

        return _uiThread.WaitAsync(cancellationToken);
    }
}
