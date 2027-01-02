using System.Threading.Channels;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Agents;
using Brushka.Windows.UnitTests.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using static Brushka.Windows.UnitTests.Support.Waiting;

namespace Brushka.Windows.UnitTests.Pairing;

public sealed class ResetListenerTests
{
    private const string Hello = """{"type":"hello","protocolVersion":1}""";

    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(10);
    private static readonly string[] _invalidLines = ["{", new('x', ChannelProtocol.MaxLineBytes + 1), Hello];

    private Channel<AgentConnection> _connections = null!;
    private Stream? _current;
    private IAgentPipe _pipe = null!;
    private IAgentPipes _pipes = null!;
    private IPairingReset _reset = null!;
    private RecordingTimeProvider _time = null!;
    private FakeLogger<ResetListener> _logger = null!;
    private CancellationTokenSource _cancellation = null!;
    private ResetListener _listener = null!;
    private Task _running = null!;

    [SetUp]
    public void SetUp()
    {
        _connections = Channel.CreateUnbounded<AgentConnection>();
        _pipe = Substitute.For<IAgentPipe>();
        _pipe.Accept(default).ReturnsForAnyArgs(call => Accept(call.Arg<CancellationToken>()));
        _pipe.When(pipe => pipe.Disconnect()).Do(_ => _current?.Dispose());
        _pipes = Substitute.For<IAgentPipes>();
        _pipes.CreateForAdministrators(ResetProtocol.PipeName).Returns(new AgentPipeCreated(_pipe));
        _reset = Substitute.For<IPairingReset>();
        _reset.Reset(default).ReturnsForAnyArgs(new PairingWasReset());
        _time = new RecordingTimeProvider();
        _logger = new FakeLogger<ResetListener>();
        _cancellation = new CancellationTokenSource();
        _listener = new ResetListener(_pipes, _reset, _time, _logger);
        _running = Task.CompletedTask;
    }

    // Also proves that the listener did not fail.
    [TearDown]
    public async Task TearDown()
    {
        await _cancellation.CancelAsync();
        try
        {
            await _running.WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (OperationCanceledException)
        {
            // The requested stop.
        }

        _cancellation.Dispose();
        _pipe.Dispose();
    }

    [Test]
    public async Task Run_ResetsAndAnswersDone_WhenRequestIsValid()
    {
        // Arrange
        Run();
        var client = Connect();

        // Act
        await client.Send(new ResetPairing());

        // Assert
        var reply = await client.Receive();
        reply.ShouldBe(new ResetDone());
        await _reset.ReceivedWithAnyArgs(1).Reset(default);
    }

    [Test]
    public async Task Run_AnswersFailed_WhenResetFails()
    {
        // Arrange
        _reset.Reset(default).ReturnsForAnyArgs(new LocalDatabaseError(13));
        Run();
        var client = Connect();

        // Act
        await client.Send(new ResetPairing());

        // Assert
        var reply = await client.Receive();
        reply.ShouldBe(new ResetFailed());
    }

    [TestCaseSource(nameof(_invalidLines))]
    public async Task Run_ResetsNothing_WhenMessageIsInvalid(string line)
    {
        // Arrange
        Run();
        var client = Connect();

        // Act
        await client.SendText(line + "\n");

        // Assert
        var reply = await client.Receive();
        reply.ShouldBeNull();
        await _reset.DidNotReceiveWithAnyArgs().Reset(default);
    }

    [Test]
    public async Task Run_EndsConnection_WhenClientIsSilentForTenSeconds()
    {
        // Arrange
        Run();
        var silent = Connect();
        var limit = await _time.WaitForDelay(Token);

        // Act
        _time.Advance(limit);
        var nextReply = await ServeNext();

        // Assert
        limit.ShouldBe(_limit);
        var reply = await silent.Receive();
        reply.ShouldBeNull();
        nextReply.ShouldBe(new ResetDone());
        // Only the next client's request.
        await _reset.ReceivedWithAnyArgs(1).Reset(default);
    }

    [Test]
    public async Task Run_AnswersDone_WhenResetTakesLongerThanLimit()
    {
        // Arrange
        var reset = HoldReset();
        Run();
        var client = Connect();
        await client.Send(new ResetPairing());
        await reset.Started.WaitAsync(_limit, Token);

        // Act
        _time.Advance(_limit);
        reset.Finish();

        // Assert
        var reply = await client.Receive();
        reply.ShouldBe(new ResetDone());
    }

    [Test]
    public async Task Run_ResetsOnce_WhenClientSendsTwoRequests()
    {
        // Arrange
        Run();
        var client = Connect();

        // Act
        await client.Send(new ResetPairing());
        await client.Send(new ResetPairing());

        // Assert
        await client.Receive();
        client.Leave();
        await Until(IsDisconnected);
        await _reset.ReceivedWithAnyArgs(1).Reset(default);
    }

    [Test]
    public async Task Run_KeepsConnectionUntilClientLeaves_WhenAnswerWasSent()
    {
        // Arrange
        Run();
        var client = Connect();
        await client.Send(new ResetPairing());
        await client.Receive();

        // Act
        await Task.Delay(TimeSpan.FromMilliseconds(100), Token);
        var wasDisconnected = IsDisconnected();
        client.Leave();

        // Assert
        wasDisconnected.ShouldBeFalse();
        await Until(IsDisconnected);
    }

    [Test]
    public async Task Run_EndsConnection_WhenClientStaysTenSecondsAfterAnswer()
    {
        // Arrange
        Run();
        var client = Connect();
        await client.Send(new ResetPairing());
        await client.Receive();

        // Act
        _time.Advance(_limit);
        var nextReply = await ServeNext();

        // Assert
        var end = await client.Receive();
        end.ShouldBeNull();
        nextReply.ShouldBe(new ResetDone());
    }

    [Test]
    public async Task Run_ServesNextClient_WhenClientLeavesBeforeAnswer()
    {
        // Arrange
        var reset = HoldReset();
        Run();
        var client = Connect();
        await client.Send(new ResetPairing());
        await reset.Started.WaitAsync(_limit, Token);

        // Act
        client.Leave();
        reset.Finish();
        var nextReply = await ServeNext();

        // Assert
        nextReply.ShouldBe(new ResetDone());
    }

    [Test]
    public async Task Run_WarnsOnceAndEnds_WhenPipeCannotBeCreated()
    {
        // Arrange
        _pipes.CreateForAdministrators(ResetProtocol.PipeName).Returns(new PipeCreationFailedError(5));

        // Act
        await _listener.Run(Token).WaitAsync(_limit, Token);

        // Assert
        var warning = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        warning.Level.ShouldBe(LogLevel.Warning);
        warning.GetStructuredStateValue("Win32Error").ShouldBe("5");
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private void Run() => _running = _listener.Run(_cancellation.Token);

    private MessagePeer<ResetRequest, ResetReply> Connect()
    {
        var context = ChannelJsonContext.Default;
        var client = new MessagePeer<ResetRequest, ResetReply>(context.ResetRequest, context.ResetReply);
        _connections.Writer.TryWrite(new AgentConnection(client.Stream, ProcessId: 100));
        return client;
    }

    private async Task<AgentConnection> Accept(CancellationToken cancellationToken)
    {
        var connection = await _connections.Reader.ReadAsync(cancellationToken);
        _current = connection.Stream;
        return connection;
    }

    private bool IsDisconnected() =>
        _pipe.ReceivedCalls().Any(call => call.GetMethodInfo().Name == nameof(IAgentPipe.Disconnect));

    private async Task<ResetReply?> ServeNext()
    {
        var next = Connect();
        await next.Send(new ResetPairing());
        return await next.Receive();
    }

    private HeldReset HoldReset()
    {
        var held = new HeldReset();
        _reset.Reset(default).ReturnsForAnyArgs(_ => held.Run());
        return held;
    }

    private sealed class HeldReset
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _finish = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Started => _started.Task;

        public void Finish() => _finish.TrySetResult();

        public async Task<ResetPairingResult> Run()
        {
            _started.TrySetResult();
            await _finish.Task;
            return new PairingWasReset();
        }
    }
}
