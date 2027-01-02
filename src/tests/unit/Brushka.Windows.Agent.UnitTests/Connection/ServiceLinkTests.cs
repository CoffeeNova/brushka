using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Channels;
using NSubstitute.ExceptionExtensions;

namespace Brushka.Windows.Agent.UnitTests.Connection;

public sealed class ServiceLinkTests
{
    private static readonly AgentStatus _connected = new(IsConnected: true, MinutesLeft: null);
    private static readonly AgentStatus _disconnected = new(IsConnected: false, MinutesLeft: null);

    private LinkFixture _fixture = null!;

    [SetUp]
    public void SetUp() => _fixture = new LinkFixture();

    [TearDown]
    public async Task TearDown() => await _fixture.DisposeAsync();

    [Test]
    public async Task Run_SendsHelloThenHeartbeats_WhenServiceAnswers()
    {
        // Arrange
        var service = await _fixture.Greet();

        // Act
        await _fixture.Pass(5);

        // Assert
        var message = await service.Receive();
        message.ShouldBe(new AgentHeartbeat());
        await _fixture.Connector.Received(1).Connect(LinkFixture.PipeName, Arg.Any<CancellationToken>());
        _fixture.State.Current.ShouldBe(_connected);
    }

    [Test]
    public async Task Run_SendsNoHeartbeat_WhenUiThreadIsBlocked()
    {
        // Arrange
        var service = await _fixture.Greet();
        _fixture.BlockUi();

        // Act
        await _fixture.Pass(5);
        await _fixture.WaitForBlockedCall();

        // Assert
        // The hello and the first heartbeat.
        await service.Stream.ReceivedWithAnyArgs(2).WriteAsync(default(ReadOnlyMemory<byte>));
    }

    [Test]
    public async Task Run_SendsHeartbeat_WhenUiThreadIsFreeAgain()
    {
        // Arrange
        var service = await _fixture.Greet();
        _fixture.BlockUi();
        await _fixture.Pass(5);
        await _fixture.WaitForBlockedCall();

        // Act
        _fixture.ReleaseUi();

        // Assert
        var message = await service.Receive();
        message.ShouldBe(new AgentHeartbeat());
    }

    [Test]
    public async Task Run_Throws_WhenHeartbeatFails()
    {
        // Arrange
        await _fixture.Greet();
        _fixture.Dispatcher.Run(default!, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("boom"));
        await _fixture.Pass(5);

        // Act and Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(_fixture.End);
        exception.Message.ShouldBe("boom");
    }

    [Test]
    public async Task Run_UpdatesState_WhenTimeLeftArrives()
    {
        // Arrange
        var service = await _fixture.Greet();

        // Act
        await service.Send(new ServiceTimeLeft(80));

        // Assert
        await LinkFixture.Until(() => _fixture.State.Current == new AgentStatus(IsConnected: true, MinutesLeft: 80));
    }

    [Test]
    public async Task Run_UpdatesStateOnlyThroughDispatcher_WhenTimeLeftArrives()
    {
        // Arrange
        var service = await _fixture.Greet();
        _fixture.BlockUi();

        // Act
        await service.Send(new ServiceTimeLeft(80));
        await _fixture.WaitForBlockedCall();

        // Assert
        _fixture.State.Current.ShouldBe(_connected);
    }

    [Test]
    public async Task Run_ClearsTimeLeft_WhenConnectionIsLost()
    {
        // Arrange
        var service = await _fixture.Greet();
        await service.Send(new ServiceTimeLeft(80));
        await LinkFixture.Until(() => _fixture.State.Current.MinutesLeft == 80);

        // Act
        service.Leave();

        // Assert
        await LinkFixture.Until(() => _fixture.State.Current == _disconnected);
    }

    [Test]
    public async Task Run_UpdatesPairing_WhenStatusArrives()
    {
        // Arrange
        var service = await _fixture.Greet();

        // Act
        await service.Send(new ServicePairing(new PairingPreparing()));

        // Assert
        await LinkFixture.Until(() => _fixture.State.Current == _connected with { Pairing = new PairingPreparing() });
    }

    [Test]
    public async Task Run_KeepsTimeLeft_WhenPairingArrives()
    {
        // Arrange
        var service = await _fixture.Greet();
        await service.Send(new ServiceTimeLeft(80));

        // Act
        await service.Send(new ServicePairing(new PairingConnected("Smith")));

        // Assert
        var expected = new AgentStatus(IsConnected: true, MinutesLeft: 80, new PairingConnected("Smith"));
        await LinkFixture.Until(() => _fixture.State.Current == expected);
    }

    [Test]
    public async Task Run_KeepsPairing_WhenTimeLeftArrives()
    {
        // Arrange
        var service = await _fixture.Greet();
        await service.Send(new ServicePairing(new PairingConnected("Smith")));

        // Act
        await service.Send(new ServiceTimeLeft(80));

        // Assert
        var expected = new AgentStatus(IsConnected: true, MinutesLeft: 80, new PairingConnected("Smith"));
        await LinkFixture.Until(() => _fixture.State.Current == expected);
    }

    [Test]
    public async Task Run_ClearsPairing_WhenConnectionIsLost()
    {
        // Arrange
        var service = await _fixture.Greet();
        await service.Send(new ServicePairing(new PairingStopped()));
        await LinkFixture.Until(() => _fixture.State.Current.Pairing is not null);

        // Act
        service.Leave();

        // Assert
        await LinkFixture.Until(() => _fixture.State.Current == _disconnected);
    }

    [Test]
    public async Task Run_UpdatesOverlay_WhenOrderArrives()
    {
        // Arrange
        var service = await _fixture.Greet();

        // Act
        await service.Send(new ServiceOverlay(true));
        await LinkFixture.Until(() => _fixture.State.Current == _connected with { IsOverlayShown = true });
        await service.Send(new ServiceOverlay(false));

        // Assert
        await LinkFixture.Until(() => _fixture.State.Current == _connected);
    }

    [Test]
    public async Task Run_KeepsOverlay_WhenPairingArrives()
    {
        // Arrange
        var service = await _fixture.Greet();
        await service.Send(new ServiceOverlay(true));

        // Act
        await service.Send(new ServicePairing(new PairingPreparing()));

        // Assert
        var expected = _connected with { Pairing = new PairingPreparing(), IsOverlayShown = true };
        await LinkFixture.Until(() => _fixture.State.Current == expected);
    }

    [Test]
    public async Task Run_KeepsPairing_WhenOverlayArrives()
    {
        // Arrange
        var service = await _fixture.Greet();
        await service.Send(new ServicePairing(new PairingPreparing()));

        // Act
        await service.Send(new ServiceOverlay(true));

        // Assert
        var expected = _connected with { Pairing = new PairingPreparing(), IsOverlayShown = true };
        await LinkFixture.Until(() => _fixture.State.Current == expected);
    }

    [Test]
    public async Task Run_HidesOverlay_WhenConnectionIsLost()
    {
        // Arrange
        var service = await _fixture.Greet();
        await service.Send(new ServiceOverlay(true));
        await LinkFixture.Until(() => _fixture.State.Current.IsOverlayShown);

        // Act
        service.Leave();

        // Assert
        await LinkFixture.Until(() => _fixture.State.Current == _disconnected);
    }

    [Test]
    public async Task ConfirmOverlay_SendsMessage_WhenConnected()
    {
        // Arrange
        var service = await _fixture.Greet();

        // Act
        _fixture.ConfirmOverlay();

        // Assert
        var message = await service.Receive();
        message.ShouldBe(new AgentOverlayShown());
    }

    [Test]
    public async Task ConfirmOverlay_SendsNothing_WhenNotConnected()
    {
        // Arrange
        var first = await _fixture.Greet();
        first.Leave();
        await LinkFixture.Until(() => _fixture.State.Current == _disconnected);
        var second = _fixture.Offer();

        // Act
        _fixture.ConfirmOverlay();
        await _fixture.Pass(1);
        await LinkFixture.Welcome(second);
        await _fixture.Pass(5);
        var next = await second.Receive();

        // Assert
        next.ShouldBe(new AgentHeartbeat());
    }

    [Test]
    public async Task StartPairing_SendsRequest_WhenConnected()
    {
        // Arrange
        var service = await _fixture.Greet();

        // Act
        _fixture.StartPairing();

        // Assert
        var message = await service.Receive();
        message.ShouldBe(new AgentStartPairing());
    }

    [Test]
    public async Task StartPairing_SendsNothing_WhenNotConnected()
    {
        // Arrange
        var first = await _fixture.Greet();
        first.Leave();
        await LinkFixture.Until(() => _fixture.State.Current == _disconnected);
        var second = _fixture.Offer();

        // Act
        _fixture.StartPairing();
        await _fixture.Pass(1);
        await LinkFixture.Welcome(second);
        await _fixture.Pass(5);
        var next = await second.Receive();

        // Assert
        next.ShouldBe(new AgentHeartbeat());
    }

    [Test]
    public async Task StartPairing_SendsWholeMessages_WhenHeartbeatIsSentAtTheSameTime()
    {
        // Arrange
        const int Requests = 50;
        var service = await _fixture.Greet();

        // Act
        var requesting = Task.Run(() => RequestPairings(Requests));
        for (var heartbeat = 0; heartbeat < 5; heartbeat++)
            await _fixture.Pass(5);

        await requesting;

        // Assert
        var messages = await Receive(service, Requests + 5);
        messages.OfType<AgentStartPairing>().Count().ShouldBe(Requests);
        messages.OfType<AgentHeartbeat>().Count().ShouldBe(5);
    }

    [Test]
    public async Task Run_ConnectsAgainAfterOneSecond_WhenConnectionIsLost()
    {
        // Arrange
        var first = await _fixture.Greet();
        var second = _fixture.Offer();

        // Act
        first.Leave();
        await _fixture.Pass(1);

        // Assert
        await LinkFixture.Welcome(second);
    }

    [Test]
    public async Task Run_KeepsConnecting_WhenServiceIsGoneForLongerThanTenSeconds()
    {
        // Arrange
        var first = await _fixture.Greet();
        first.Leave();
        for (var second = 0; second < 15; second++)
            await _fixture.Pass(1);

        // Act
        var later = _fixture.Offer();
        await _fixture.Pass(1);

        // Assert
        await LinkFixture.Welcome(later);
        _fixture.Running.IsCompleted.ShouldBeFalse();
    }

    [Test]
    public async Task Run_ReturnsNeverWelcomed_WhenPipeStaysSilentForTenSeconds()
    {
        // Arrange
        _fixture.Offer();
        _fixture.Start();
        _fixture.Time.Advance(TimeSpan.FromSeconds(9));
        var endedEarly = _fixture.Running.IsCompleted;

        // Act
        _fixture.Time.Advance(TimeSpan.FromSeconds(1));

        // Assert
        var end = await _fixture.End();
        end.ShouldBe(LinkEnd.NeverWelcomed);
        endedEarly.ShouldBeFalse();
    }

    [Test]
    public async Task Run_ReturnsNeverWelcomed_WhenThereIsNoPipe()
    {
        // Arrange
        _fixture.Start();

        // Act
        for (var second = 0; second < 10; second++)
            await _fixture.Pass(1);

        // Assert
        var end = await _fixture.End();
        end.ShouldBe(LinkEnd.NeverWelcomed);
        _fixture.Connector.ReceivedCalls().Count().ShouldBeGreaterThan(1);
    }

    [Test]
    public async Task Run_ReturnsNeverWelcomed_WhenPipeClosesAtOnce()
    {
        // Arrange
        _fixture.Offer().Leave();
        _fixture.Start();

        // Act
        for (var second = 0; second < 10; second++)
            await _fixture.Pass(1);

        // Assert
        var end = await _fixture.End();
        end.ShouldBe(LinkEnd.NeverWelcomed);
    }

    [TestCase("""{"type":"welcome","protocolVersion":2}""")]
    [TestCase("""{"type":"timeLeft","minutes":5}""")]
    [TestCase("{")]
    public async Task Run_EndsConnectionWithoutConnecting_WhenFirstAnswerIsNoValidWelcome(string line)
    {
        // Arrange
        var service = _fixture.Offer();
        _fixture.Start();
        await service.Receive();

        // Act
        await service.SendText(line + "\n");

        // Assert
        var message = await service.Receive();
        message.ShouldBeNull();
        _fixture.State.Current.ShouldBe(_disconnected);
    }

    [Test]
    public async Task Run_ReturnsStopped_WhenCancelledWhileConnecting()
    {
        // Arrange
        _fixture
            .Connector.Connect(default!, default)
            .ReturnsForAnyArgs(call => NeverConnects(call.Arg<CancellationToken>()));
        _fixture.Start();

        // Act
        await _fixture.Cancel();

        // Assert
        var end = await _fixture.End();
        end.ShouldBe(LinkEnd.Stopped);
    }

    [Test]
    public async Task Run_ReturnsStopped_WhenCancelledWhileConnected()
    {
        // Arrange
        var service = await _fixture.Greet();

        // Act
        await _fixture.Cancel();

        // Assert
        var end = await _fixture.End();
        end.ShouldBe(LinkEnd.Stopped);
        var message = await service.Receive();
        message.ShouldBeNull();
    }

    [Test]
    public async Task Run_ReturnsStopped_WhenCancelledInPause()
    {
        // Arrange
        _fixture.Start();
        await _fixture.Time.WaitForDelay(CancellationToken.None);
        await _fixture.Time.WaitForDelay(CancellationToken.None);

        // Act
        await _fixture.Cancel();

        // Assert
        var end = await _fixture.End();
        end.ShouldBe(LinkEnd.Stopped);
    }

    private static async Task<ConnectResult> NeverConnects(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return new ServiceUnavailableError();
    }

    private static async Task<List<AgentMessage?>> Receive(MessagePeer<ServiceMessage, AgentMessage> service, int count)
    {
        List<AgentMessage?> messages = [];
        for (var message = 0; message < count; message++)
            messages.Add(await service.Receive());

        return messages;
    }

    private async Task RequestPairings(int count)
    {
        for (var request = 0; request < count; request++)
        {
            _fixture.StartPairing();
            await Task.Yield();
        }
    }
}
