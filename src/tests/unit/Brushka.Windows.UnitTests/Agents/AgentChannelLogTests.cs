using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Channels;
using Brushka.Windows.UnitTests.Support;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using static Brushka.Windows.UnitTests.Support.Waiting;

namespace Brushka.Windows.UnitTests.Agents;

public sealed class AgentChannelLogTests
{
    private const string Secret = "S-1-5-21-secret";

    private ChannelFixture _fixture = null!;

    [SetUp]
    public void SetUp() => _fixture = new ChannelFixture();

    [TearDown]
    public async Task TearDown() => await _fixture.DisposeAsync();

    [Test]
    public async Task Serve_LogsConnectAndDisconnect_WhenAgentComesAndGoes()
    {
        // Arrange
        _fixture.Serve();
        var agent = await _fixture.Greet();

        // Act
        agent.Leave();
        await Until(() => Records.Count == 2);

        // Assert
        Records.ShouldAllBe(record => record.Level == LogLevel.Information);
        Records.ShouldAllBe(record => record.GetStructuredStateValue("SessionId") == "1");
        AssertNothingPrivate();
    }

    [Test]
    public async Task Serve_LogsConnectionOnce_WhenAgentReconnectsRepeatedly()
    {
        // Arrange
        _fixture.Serve();
        var first = await _fixture.Greet();
        first.Leave();
        var second = await _fixture.Greet();
        second.Leave();

        // Act
        var agent = await _fixture.Greet();
        agent.Leave();
        await Until(() => Records.Count(record => record.Level == LogLevel.Debug) == 4);

        // Assert
        Records.Count(record => record.Level == LogLevel.Information).ShouldBe(2);
    }

    [Test]
    public async Task Serve_WarnsOnce_WhenProcessesAreRefusedRepeatedly()
    {
        // Arrange
        _fixture.Serve();
        await Refused(_fixture.Connect(999));

        // Act
        await Refused(_fixture.Connect(998));

        // Assert
        Records.ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
        AssertNothingPrivate();
    }

    [Test]
    public async Task Serve_WarnsOnce_WhenInvalidMessagesRepeat()
    {
        // Arrange
        _fixture.Serve();
        await SendInvalid();

        // Act
        await SendInvalid();

        // Assert
        var warning = Records.ShouldHaveSingleItem();
        warning.Level.ShouldBe(LogLevel.Warning);
        warning.GetStructuredStateValue("Problem").ShouldBe("Malformed");
        AssertNothingPrivate();
    }

    [Test]
    public async Task Serve_EndsConnection_WhenStartPairingComesBeforeHello()
    {
        // Arrange
        _fixture.Pairing.Report(new PairingStopped());
        _fixture.Serve();
        var agent = _fixture.Connect(ChannelFixture.ProcessId);

        // Act
        await agent.Send(new AgentStartPairing());

        // Assert
        var message = await agent.Receive();
        message.ShouldBeNull();
        Records.ShouldHaveSingleItem().GetStructuredStateValue("Problem").ShouldBe("StartBeforeHello");
        _fixture.Pairing.Current.ShouldBe(new PairingStopped());
    }

    [Test]
    public async Task Serve_LogsNoCodeOrFamily_WhenStatusIsSent()
    {
        // Arrange
        _fixture.Pairing.Report(new PairingCode("BCDF-GHJK", "https://panel.example/x"));
        _fixture.Serve();
        var agent = await _fixture.Greet();
        await agent.Receive();

        // Act
        _fixture.Pairing.Report(new PairingConnected("Smith"));
        await agent.Receive();
        agent.Leave();
        await Until(() => Records.Count == 2);

        // Assert
        var texts = Records.SelectMany(LogTexts.Of).ToList();
        string[] secrets = ["BCDF-GHJK", "panel.example", "Smith"];
        texts.ShouldAllBe(text => !secrets.Any(secret => text.Contains(secret, StringComparison.Ordinal)));
    }

    private IReadOnlyList<FakeLogRecord> Records => _fixture.Logger.Collector.GetSnapshot();

    private async Task SendInvalid()
    {
        var agent = _fixture.Connect(ChannelFixture.ProcessId);
        await agent.SendText(Secret + "\n");
        var message = await agent.Receive();
        message.ShouldBeNull();
    }

    // The pause after a refusal has to pass before the next connection is accepted.
    private async Task Refused(MessagePeer<AgentMessage, ServiceMessage> stranger)
    {
        var message = await stranger.Receive();
        message.ShouldBeNull();
        _fixture.Time.Advance(await _fixture.Time.WaitForDelay(TestContext.CurrentContext.CancellationToken));
    }

    private void AssertNothingPrivate()
    {
        var texts = Records.SelectMany(LogTexts.Of).ToList();
        texts.ShouldAllBe(text => !text.Contains("S-1-", StringComparison.Ordinal));
        texts.ShouldAllBe(text => !text.Contains(ChannelFixture.PipeName, StringComparison.Ordinal));
    }
}
