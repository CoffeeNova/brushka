using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.UnitTests.Threading;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent.UnitTests.Connection;

internal sealed class LinkFixture : IAsyncDisposable
{
    public const string PipeName = "test-pipe";

    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly CancellationTokenSource _cancellation = new();
    private readonly ServiceLink _link;

    public LinkFixture()
    {
        _link = new ServiceLink(Connector, State, Dispatcher, Time);
    }

    public FakePipeConnector Connector { get; } = new();

    public AgentState State { get; } = new();

    public ManualDispatcher Dispatcher { get; } = new();

    public RecordingTimeProvider Time { get; } = new();

    public Task<LinkEnd> Running { get; private set; } = Task.FromResult(LinkEnd.Stopped);

    public void Start() => Running = _link.Run(PipeName, _cancellation.Token);

    public Task Cancel() => _cancellation.CancelAsync();

    public Task<LinkEnd> End() => Running.WaitAsync(_waitLimit);

    // Offers a connection, starts the link, and greets it.
    public async Task<FakeService> Greet()
    {
        var service = Connector.Offer();
        Start();
        await Welcome(service);
        return service;
    }

    public static async Task Welcome(FakeService service)
    {
        var hello = await service.Receive();
        hello.ShouldBe(new AgentHello(1));
        await service.Welcome();
        var heartbeat = await service.Receive();
        heartbeat.ShouldBe(new AgentHeartbeat());
    }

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
}
