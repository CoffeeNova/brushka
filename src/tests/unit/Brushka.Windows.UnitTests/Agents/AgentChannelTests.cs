using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.UnitTests.Agents;

public sealed class AgentChannelTests
{
    private const string Hello = """{"type":"hello","protocolVersion":1}""" + "\n";
    private const string Heartbeat = """{"type":"heartbeat"}""" + "\n";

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
        var agent = _fixture.Pipe.Connect(ChannelFixture.ProcessId);

        // Act
        await agent.Send(new AgentHello(1));

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServiceWelcome(1));
    }

    [TestCase("""{"type":"hello","protocolVersion":2}""" + "\n")]
    [TestCase(Heartbeat)]
    [TestCase("{\n")]
    public async Task Serve_Disconnects_WhenFirstMessageIsRefused(string text)
    {
        // Arrange
        _fixture.Serve();
        var agent = _fixture.Pipe.Connect(ChannelFixture.ProcessId);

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
        var stranger = _fixture.Pipe.Connect(999);

        // Assert
        var message = await stranger.Receive();
        message.ShouldBeNull();
    }

    [Test]
    public async Task Serve_AcceptsAgentAfterOneSecond_WhenProcessWasRefused()
    {
        // Arrange
        _fixture.Serve();
        await _fixture.Pipe.Connect(999).Receive();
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
        var agent = _fixture.Pipe.Connect(999);

        // Act
        await agent.Send(new AgentHello(1));

        // Assert
        var message = await agent.Receive();
        message.ShouldBe(new ServiceWelcome(1));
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
        _fixture.Pipe.Connect(ChannelFixture.ProcessId);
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
}
