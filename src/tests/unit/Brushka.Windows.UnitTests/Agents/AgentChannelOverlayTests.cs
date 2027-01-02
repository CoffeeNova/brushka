using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Channels;

namespace Brushka.Windows.UnitTests.Agents;

public sealed class AgentChannelOverlayTests
{
    private static readonly TestCaseData[] _invalidLines =
    [
        new TestCaseData("""{"type":"overlayShown""" + "\n").SetArgDisplayNames("malformed"),
        new TestCaseData(
            $$"""{"type":"overlayShown","padding":"{{new string('x', 16 * 1024)}}"}""" + "\n"
        ).SetArgDisplayNames("oversized"),
    ];

    private ChannelFixture _fixture = null!;

    [SetUp]
    public void SetUp() => _fixture = new ChannelFixture();

    [TearDown]
    public async Task TearDown() => await _fixture.DisposeAsync();

    [Test]
    public async Task Serve_SendsOverlayAfterWelcome_WhenShown()
    {
        // Arrange
        _fixture.Overlay.Show();
        _fixture.Serve();

        // Act
        var agent = await _fixture.Greet();

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServiceOverlay(true));
    }

    [Test]
    public async Task Serve_SendsEachOverlayChange_WhenOrderChanges()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        _fixture.Overlay.Show();
        var first = await agent.Receive();
        _fixture.Overlay.Hide();
        var second = await agent.Receive();

        // Assert
        first.ShouldBe(new ServiceOverlay(true));
        second.ShouldBe(new ServiceOverlay(false));
    }

    [Test]
    public async Task Serve_SendsOverlay_WhenAgentConnectsAgain()
    {
        // Arrange
        _fixture.Overlay.Show();
        _fixture.Serve();
        var first = await _fixture.Greet();
        await first.Receive();
        first.Leave();

        // Act
        var second = await _fixture.Greet();

        // Assert
        var message = await second.Receive();
        message.ShouldBe(new ServiceOverlay(true));
    }

    [Test]
    public async Task Serve_SendsOverlayOnlyToItsSignIn_WhenTwoChannelsRun()
    {
        // Arrange
        await using var other = new ChannelFixture(_fixture.Pairing);
        _fixture.Serve();
        other.Serve();
        var agent = await _fixture.Greet();
        var otherAgent = await other.Greet();

        // Act
        _fixture.Overlay.Show();
        var message = await agent.Receive();
        _fixture.Pairing.Report(new PairingPreparing());

        // Assert
        message.ShouldBe(new ServiceOverlay(true));
        var otherMessage = await otherAgent.Receive();
        otherMessage.ShouldBe(new ServicePairing(new PairingPreparing()));
    }

    [Test]
    public async Task Serve_ConfirmsOverlay_WhenAgentReportsIt()
    {
        // Arrange
        var agent = await GreetShown();

        // Act
        await agent.Send(new AgentOverlayShown());

        // Assert
        await ChannelFixture.Until(() => _fixture.Overlay.IsConfirmed);
    }

    [Test]
    public async Task Serve_KeepsConfirmation_WhenAgentReportsItTwice()
    {
        // Arrange
        var agent = await GreetShown();

        // Act
        await agent.Send(new AgentOverlayShown());
        await agent.Send(new AgentOverlayShown());
        await agent.Send(new AgentHeartbeat());

        // Assert
        await ChannelFixture.Until(() => _fixture.Channel.HasHeartbeat);
        _fixture.Overlay.IsConfirmed.ShouldBeTrue();
    }

    [Test]
    public async Task Serve_KeepsConnectionUnconfirmed_WhenOverlayIsReportedWhileHidden()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        await agent.Send(new AgentOverlayShown());
        await agent.Send(new AgentHeartbeat());
        await ChannelFixture.Until(() => _fixture.Channel.HasHeartbeat);
        _fixture.Pairing.Report(new PairingPreparing());

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServicePairing(new PairingPreparing()));
        _fixture.Overlay.IsConfirmed.ShouldBeFalse();
    }

    [Test]
    public async Task Serve_ConfirmsAgain_WhenShownAfterHide()
    {
        // Arrange
        var agent = await GreetShown();
        await agent.Send(new AgentOverlayShown());
        await ChannelFixture.Until(() => _fixture.Overlay.IsConfirmed);
        _fixture.Overlay.Hide();
        _fixture.Overlay.Show();

        // Act
        await agent.Send(new AgentOverlayShown());

        // Assert
        await ChannelFixture.Until(() => _fixture.Overlay.IsConfirmed);
    }

    [Test]
    public async Task Serve_WithdrawsConfirmation_WhenConnectionIsLost()
    {
        // Arrange
        var agent = await GreetShown();
        await agent.Send(new AgentOverlayShown());
        await ChannelFixture.Until(() => _fixture.Overlay.IsConfirmed);

        // Act
        agent.Leave();

        // Assert
        await ChannelFixture.Until(() => !_fixture.Overlay.IsConfirmed);
    }

    [TestCaseSource(nameof(_invalidLines))]
    public async Task Serve_KeepsOtherChannel_WhenOneSendsInvalidMessage(string text)
    {
        // Arrange
        await using var other = new ChannelFixture(_fixture.Pairing);
        _fixture.Serve();
        other.Serve();
        var agent = await _fixture.Greet();
        var otherAgent = await other.Greet();

        // Act
        await agent.SendText(text);
        var message = await agent.Receive();
        other.Overlay.Show();

        // Assert
        message.ShouldBeNull();
        var order = await otherAgent.Receive();
        order.ShouldBe(new ServiceOverlay(true));
    }

    [Test]
    public async Task Serve_SendsWholeMessages_WhenPairingAndOverlayChangeOften()
    {
        // Arrange
        const int Changes = 50;
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        var pairing = Task.Run(() => ReportFamilies(Changes));
        var overlay = Task.Run(() => ToggleOverlay(Changes));
        await Task.WhenAll(pairing, overlay);

        // Assert
        await ReceiveBoth(agent, new ServicePairing(Family(Changes)), new ServiceOverlay(true));
    }

    private static PairingConnected Family(int number) => new($"Family {number}");

    // Every message in between is read as a whole one, or Receive fails.
    private static async Task ReceiveBoth(
        MessagePeer<AgentMessage, ServiceMessage> agent,
        ServicePairing lastPairing,
        ServiceOverlay lastOverlay
    )
    {
        ServicePairing? pairing = null;
        ServiceOverlay? overlay = null;
        while (pairing != lastPairing || overlay != lastOverlay)
        {
            var message = await agent.Receive();
            message.ShouldNotBeNull();
            pairing = message as ServicePairing ?? pairing;
            overlay = message as ServiceOverlay ?? overlay;
        }
    }

    private async Task<MessagePeer<AgentMessage, ServiceMessage>> GreetShown()
    {
        _fixture.Overlay.Show();
        _fixture.Serve();
        var agent = await _fixture.Greet();
        await agent.Receive();
        return agent;
    }

    private async Task ReportFamilies(int count)
    {
        for (var change = 1; change <= count; change++)
        {
            _fixture.Pairing.Report(Family(change));
            await Task.Yield();
        }
    }

    private async Task ToggleOverlay(int count)
    {
        for (var change = 1; change <= count; change++)
        {
            _fixture.Overlay.Hide();
            await Task.Yield();
            _fixture.Overlay.Show();
        }
    }
}
