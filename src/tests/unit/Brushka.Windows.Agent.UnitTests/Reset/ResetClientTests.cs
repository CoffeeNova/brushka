using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Reset;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Agents;
using Brushka.Windows.UnitTests.Channels;

namespace Brushka.Windows.Agent.UnitTests.Reset;

public sealed class ResetClientTests
{
    private const string PipeName = @"ProtectedPrefix\Administrators\Brushka.Pairing";

    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(10);
    private static readonly string[] _invalidAnswers = ["{", """{"type":"welcome","protocolVersion":1}"""];

    private IPipeConnector _connector = null!;
    private RecordingTimeProvider _time = null!;
    private MessagePeer<ResetReply, ResetRequest> _service = null!;
    private ResetClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        var context = ChannelJsonContext.Default;
        _service = new MessagePeer<ResetReply, ResetRequest>(context.ResetReply, context.ResetRequest);
        _connector = Substitute.For<IPipeConnector>();
        _connector.Connect(PipeName, Arg.Any<CancellationToken>()).Returns(new ServiceConnected(_service.Stream));
        _time = new RecordingTimeProvider();
        _client = new ResetClient(_connector, _time);
    }

    [Test]
    public async Task Reset_ReturnsConfirmed_WhenServiceAnswersDone()
    {
        // Arrange
        var resetting = await SendRequest();

        // Act
        await _service.Send(new ResetDone());

        // Assert
        await AssertResult<ResetConfirmed>(resetting);
    }

    [Test]
    public async Task Reset_ReturnsConfirmed_WhenPipeIsBusyAtFirst()
    {
        // Arrange
        _connector
            .Connect(default!, default)
            .ReturnsForAnyArgs(new ServiceUnavailableError(), new ServiceConnected(_service.Stream));
        var resetting = _client.Reset(Token);
        await ExpectDelay(_limit);

        // Act
        await PassDelay(TimeSpan.FromSeconds(1));
        await _service.Receive();
        await _service.Send(new ResetDone());

        // Assert
        await AssertResult<ResetConfirmed>(resetting);
    }

    [Test]
    public async Task Reset_ReturnsError_WhenServiceAnswersFailed()
    {
        // Arrange
        var resetting = await SendRequest();

        // Act
        await _service.Send(new ResetFailed());

        // Assert
        await AssertResult<ResetNotDoneError>(resetting);
    }

    [Test]
    public async Task Reset_ReturnsError_WhenThereIsNoPipeForTenSeconds()
    {
        // Arrange
        _connector.Connect(default!, default).ReturnsForAnyArgs(new ServiceUnavailableError());
        var resetting = _client.Reset(Token);
        await ExpectDelay(_limit);

        // Act
        for (var second = 0; second < 10; second++)
            await PassDelay(TimeSpan.FromSeconds(1));

        // Assert
        await AssertResult<ResetNotDoneError>(resetting);
        _connector.ReceivedCalls().Count().ShouldBeGreaterThanOrEqualTo(10);
    }

    [Test]
    public async Task Reset_ReturnsError_WhenThereIsNoAnswerForTenSeconds()
    {
        // Arrange
        var resetting = await SendRequest();

        // Act
        _time.Advance(_limit);

        // Assert
        await AssertResult<ResetNotDoneError>(resetting);
    }

    [Test]
    public async Task Reset_ReturnsError_WhenConnectionCloses()
    {
        // Arrange
        var resetting = await SendRequest();

        // Act
        _service.Leave();

        // Assert
        await AssertResult<ResetNotDoneError>(resetting);
    }

    [TestCaseSource(nameof(_invalidAnswers))]
    public async Task Reset_ReturnsError_WhenAnswerIsInvalid(string line)
    {
        // Arrange
        var resetting = await SendRequest();

        // Act
        await _service.SendText(line + "\n");

        // Assert
        await AssertResult<ResetNotDoneError>(resetting);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static async Task AssertResult<T>(Task<ResetResult> resetting)
    {
        var result = await resetting.WaitAsync(TimeSpan.FromSeconds(5), Token);
        result.Value.ShouldBeOfType<T>();
    }

    private async Task<Task<ResetResult>> SendRequest()
    {
        var resetting = _client.Reset(Token);
        var request = await _service.Receive();
        request.ShouldBe(new ResetPairing());
        return resetting;
    }

    private async Task<TimeSpan> ExpectDelay(TimeSpan expected)
    {
        var delay = await _time.WaitForDelay(Token);
        delay.ShouldBe(expected);
        return delay;
    }

    private async Task PassDelay(TimeSpan expected)
    {
        var delay = await ExpectDelay(expected);
        _time.Advance(delay);
    }
}
