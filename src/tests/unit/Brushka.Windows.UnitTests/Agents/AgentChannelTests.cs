using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Channels;

namespace Brushka.Windows.UnitTests.Agents;

public sealed class AgentChannelTests
{
    private const string Hello = """{"type":"hello","protocolVersion":1}""" + "\n";
    private const string Heartbeat = """{"type":"heartbeat"}""" + "\n";

    private static readonly PairingCode _code = new("BCDF-GHJK", "https://panel.example/devices/add?code=BCDF-GHJK");

    private ChannelFixture _fixture = null!;

    [SetUp]
    public void SetUp() => _fixture = new ChannelFixture();

    [TearDown]
    public async Task TearDown() => await _fixture.DisposeAsync();

    [Test]
    public async Task Serve_SendsWelcome_WhenHelloIsValid()
    {
        // Arrange
        _fixture.Serve();
        var agent = _fixture.Connect(ChannelFixture.ProcessId);

        // Act
        await agent.Send(new AgentHello(1));

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServiceWelcome(1));
    }

    [TestCase("""{"type":"hello","protocolVersion":2}""" + "\n")]
    [TestCase(Heartbeat)]
    [TestCase("""{"type":"overlayShown"}""" + "\n")]
    [TestCase("{\n")]
    public async Task Serve_Disconnects_WhenFirstMessageIsRefused(string text)
    {
        // Arrange
        _fixture.Serve();
        var agent = _fixture.Connect(ChannelFixture.ProcessId);

        // Act
        await agent.SendText(text);

        // Assert
        var message = await agent.Receive();
        message.ShouldBeNull();
    }

    [Test]
    public async Task Serve_Disconnects_WhenHelloIsRepeated()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        await agent.SendText(Hello);

        // Assert
        var message = await agent.Receive();
        message.ShouldBeNull();
    }

    [Test]
    public async Task Serve_AcceptsAgain_WhenConnectionIsLost()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        agent.Leave();

        // Assert
        await _fixture.Greet();
    }

    [Test]
    public async Task Serve_AcceptsAgain_WhenConnectionEndsInsideLine()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();
        await agent.SendText("""{"type":""");

        // Act
        agent.Leave();

        // Assert
        await _fixture.Greet();
    }

    [Test]
    public async Task Serve_RefusesProcess_WhenProcessIdDiffers()
    {
        // Arrange
        _fixture.Serve();

        // Act
        var stranger = _fixture.Connect(999);

        // Assert
        var message = await stranger.Receive();
        message.ShouldBeNull();
    }

    [Test]
    public async Task Serve_AcceptsAgentAfterOneSecond_WhenProcessWasRefused()
    {
        // Arrange
        _fixture.Serve();
        await _fixture.Connect(999).Receive();
        var pause = await _fixture.Time.WaitForDelay(TestContext.CurrentContext.CancellationToken);

        // Act
        _fixture.Time.Advance(pause);
        var agent = await _fixture.Greet();

        // Assert
        pause.ShouldBe(TimeSpan.FromSeconds(1));
        agent.ShouldNotBeNull();
    }

    [Test]
    public async Task Serve_AcceptsEveryProcess_WhenProcessIdIsNull()
    {
        // Arrange
        _fixture.Serve(processId: null);
        var agent = _fixture.Connect(999);

        // Act
        await agent.Send(new AgentHello(1));

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServiceWelcome(1));
    }

    [Test]
    public async Task Serve_SendsStatusAfterWelcome_WhenStatusExists()
    {
        // Arrange
        _fixture.Pairing.Report(_code);
        _fixture.Serve();

        // Act
        var agent = await _fixture.Greet();

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServicePairing(_code));
    }

    [Test]
    public async Task Serve_SendsNothingAfterWelcome_WhenNoStatusWasReported()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        var pending = agent.Receive();
        var wasPending = !pending.IsCompleted;
        _fixture.Pairing.Report(new PairingPreparing());
        var first = await pending;

        // Assert
        wasPending.ShouldBeTrue();
        first.ShouldBe(new ServicePairing(new PairingPreparing()));
    }

    [Test]
    public async Task Serve_SendsEachChange_WhenStatusChanges()
    {
        // Arrange
        _fixture.Pairing.Report(new PairingPreparing());
        _fixture.Serve();
        var agent = await _fixture.Greet();
        await agent.Receive();

        // Act
        _fixture.Pairing.Report(_code);
        var second = await agent.Receive();
        _fixture.Pairing.Report(new PairingConnected("Smith"));
        var third = await agent.Receive();

        // Assert
        second.ShouldBe(new ServicePairing(_code));
        third.ShouldBe(new ServicePairing(new PairingConnected("Smith")));
    }

    [Test]
    public async Task Serve_SendsCurrentStatus_WhenAgentConnectsAgain()
    {
        // Arrange
        _fixture.Pairing.Report(_code);
        _fixture.Serve();
        var first = await _fixture.Greet();
        await first.Receive();
        first.Leave();

        // Act
        var second = await _fixture.Greet();

        // Assert
        var message = await second.Receive();
        message.ShouldBe(new ServicePairing(_code));
    }

    [Test]
    public async Task Serve_SendsStatusToBoth_WhenTwoChannelsShareState()
    {
        // Arrange
        await using var other = new ChannelFixture(_fixture.Pairing);
        _fixture.Serve();
        other.Serve();
        var agent = await _fixture.Greet();
        var otherAgent = await other.Greet();

        // Act
        _fixture.Pairing.Report(_code);

        // Assert
        var message = await agent.Receive();
        var otherMessage = await otherAgent.Receive();
        message.ShouldBe(new ServicePairing(_code));
        otherMessage.ShouldBe(new ServicePairing(_code));
    }

    [Test]
    public async Task Serve_SendsWholeMessages_WhenStatusChangesOften()
    {
        // Arrange
        const int Changes = 50;
        _fixture.Serve();
        var agent = _fixture.Connect(ChannelFixture.ProcessId);

        // Act
        var reporting = Task.Run(() => ReportCodes(Changes));
        await agent.Send(new AgentHello(1));
        for (var heartbeat = 0; heartbeat < 10; heartbeat++)
            await agent.Send(new AgentHeartbeat());

        await reporting;

        // Assert
        var first = await agent.Receive();
        first.ShouldBe(new ServiceWelcome(1));
        await ReceiveUntil(agent, new ServicePairing(_code with { UserCode = $"CODE-{Changes}" }));
    }

    [Test]
    public async Task Serve_ReportsPreparing_WhenAgentStartsPairingWhileStopped()
    {
        // Arrange
        _fixture.Pairing.Report(new PairingStopped());
        _fixture.Serve();
        var agent = await _fixture.Greet();
        await agent.Receive();

        // Act
        await agent.Send(new AgentStartPairing());

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServicePairing(new PairingPreparing()));
        _fixture.Pairing.Current.ShouldBe(new PairingPreparing());
    }

    [Test]
    public async Task Serve_KeepsConnectionAndStatus_WhenAgentStartsPairingWhileConnectedToFamily()
    {
        // Arrange
        var connected = new PairingConnected("Smith");
        _fixture.Pairing.Report(connected);
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        await agent.Send(new AgentStartPairing());
        await agent.Send(new AgentHeartbeat());

        // Assert
        await ChannelFixture.Until(() => _fixture.Channel.HasHeartbeat);
        _fixture.Pairing.Current.ShouldBeSameAs(connected);
    }

    [Test]
    public async Task WaitForSilence_Ends_WhenAgentSendsOnlyStartPairing()
    {
        // Arrange
        _fixture.Pairing.Report(new PairingStopped());
        _fixture.Serve();
        var agent = await _fixture.Greet();
        var silence = _fixture.WatchSilence();
        await _fixture.Pass(5);
        await agent.Send(new AgentStartPairing());
        await ChannelFixture.Until(() => _fixture.Pairing.Current is PairingPreparing);

        // Act
        await _fixture.Pass(1);

        // Assert
        await silence.WaitAsync(TimeSpan.FromSeconds(5));
        _fixture.Channel.HasHeartbeat.ShouldBeFalse();
    }

    [Test]
    public async Task WaitForSilence_Ends_WhenNoHelloWithinSixtySeconds()
    {
        // Arrange
        _fixture.Serve();
        var silence = _fixture.WatchSilence();
        await _fixture.Pass(11);
        var endedEarly = silence.IsCompleted;

        // Act
        await _fixture.Pass(1);

        // Assert
        endedEarly.ShouldBeFalse();
        await silence.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task WaitForSilence_Ends_WhenConnectedProcessSaysNothing()
    {
        // Arrange
        _fixture.Serve();
        _fixture.Connect(ChannelFixture.ProcessId);
        var silence = _fixture.WatchSilence();

        // Act
        await _fixture.Pass(12);

        // Assert
        await silence.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task WaitForSilence_Ends_WhenNoHeartbeatWithinThirtySecondsAfterHello()
    {
        // Arrange
        _fixture.Serve();
        await _fixture.Greet();
        var silence = _fixture.WatchSilence();
        await _fixture.Pass(5);
        var endedEarly = silence.IsCompleted;

        // Act
        await _fixture.Pass(1);

        // Assert
        endedEarly.ShouldBeFalse();
        await silence.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task WaitForSilence_StartsThirtySecondsAgain_WhenHeartbeatArrives()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();
        var silence = _fixture.WatchSilence();
        await _fixture.Pass(5);

        // Act
        await agent.SendText(Heartbeat);
        await ChannelFixture.Until(() => _fixture.Channel.HasHeartbeat);
        await _fixture.Pass(5);

        // Assert
        silence.IsCompleted.ShouldBeFalse();
    }

    [Test]
    public async Task WaitForSilence_Ends_WhenThirtySecondsPassAfterHeartbeat()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();
        var silence = _fixture.WatchSilence();
        await _fixture.Pass(5);
        await agent.SendText(Heartbeat);
        await ChannelFixture.Until(() => _fixture.Channel.HasHeartbeat);
        await _fixture.Pass(5);

        // Act
        await _fixture.Pass(1);

        // Assert
        await silence.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Test]
    public async Task WaitForSilence_Ends_WhenOnlyHelloIsRepeatedOnNewConnections()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();
        var silence = _fixture.WatchSilence();
        await _fixture.Pass(5);
        agent.Leave();
        await _fixture.Greet();

        // Act
        await _fixture.Pass(1);

        // Assert
        await silence.WaitAsync(TimeSpan.FromSeconds(5));
        _fixture.Channel.HasHeartbeat.ShouldBeFalse();
    }

    [Test]
    public async Task WaitForSilence_KeepsWaiting_WhenPcSleeps()
    {
        // Arrange
        _fixture.Serve();
        await _fixture.Greet();
        var silence = _fixture.WatchSilence();
        await _fixture.Time.WaitForDelay(TestContext.CurrentContext.CancellationToken);

        // Act
        _fixture.Clock.Advance(TimeSpan.FromSeconds(5));
        _fixture.Time.Advance(TimeSpan.FromHours(8));

        // Assert
        await _fixture.Time.WaitForDelay(TestContext.CurrentContext.CancellationToken);
        silence.IsCompleted.ShouldBeFalse();
    }

    [Test]
    public async Task WaitForSilence_Ends_WhenAgentSendsOnlyOverlayShown()
    {
        // Arrange
        _fixture.Overlay.Show();
        _fixture.Serve();
        var agent = await _fixture.Greet();
        var silence = _fixture.WatchSilence();
        await _fixture.Pass(5);
        await agent.Send(new AgentOverlayShown());
        await ChannelFixture.Until(() => _fixture.Overlay.IsConfirmed);

        // Act
        await _fixture.Pass(1);

        // Assert
        await silence.WaitAsync(TimeSpan.FromSeconds(5));
        _fixture.Channel.HasHeartbeat.ShouldBeFalse();
    }

    private static async Task ReceiveUntil(MessagePeer<AgentMessage, ServiceMessage> agent, ServiceMessage last)
    {
        ServiceMessage? message;
        do
        {
            var received = await agent.Receive();
            message = received.ShouldBeOfType<ServicePairing>();
        } while (message != last);
    }

    private async Task ReportCodes(int count)
    {
        for (var change = 1; change <= count; change++)
        {
            _fixture.Pairing.Report(_code with { UserCode = $"CODE-{change}" });
            await Task.Yield();
        }
    }
}
