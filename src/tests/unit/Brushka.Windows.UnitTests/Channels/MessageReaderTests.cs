using System.Text;
using Brushka.Windows.Contracts.Channel;
using NSubstitute.ExceptionExtensions;
using NSubstitute.Extensions;

namespace Brushka.Windows.UnitTests.Channels;

public sealed class MessageReaderTests
{
    private const string Heartbeat = """{"type":"heartbeat"}""";
    private const int MaxLineBytes = 16384;

    private static readonly TestCaseData[] _malformedLines =
    [
        new TestCaseData("{"u8.ToArray()).SetArgDisplayNames("open brace"),
        new TestCaseData(""u8.ToArray()).SetArgDisplayNames("empty"),
        new TestCaseData("null"u8.ToArray()).SetArgDisplayNames("null"),
        new TestCaseData("""{"type":"grantTime"}"""u8.ToArray()).SetArgDisplayNames("unknown type"),
        new TestCaseData("""{"protocolVersion":1}"""u8.ToArray()).SetArgDisplayNames("no type"),
        new TestCaseData("""{"type":"hello"}"""u8.ToArray()).SetArgDisplayNames("no version"),
        new TestCaseData("""{"type":"heartbeat","minutes":5}"""u8.ToArray()).SetArgDisplayNames("unknown property"),
        new TestCaseData(new byte[] { 0x7B, 0xFF, 0x7D }).SetArgDisplayNames("not UTF-8"),
        new TestCaseData((byte[])[.. "{\"type\":\"heartbeat\",\"x\":\""u8, 0xC3, .. "\"}"u8]).SetArgDisplayNames(
            "not UTF-8 in an ignored value"
        ),
    ];

    [Test]
    public async Task ReadAll_ReturnsMessage_WhenLineArrivesInPieces()
    {
        // Arrange
        using var stream = Chunks("""{"type":"hea""", """rtbeat"}""", "\n");

        // Act
        var results = await ReadAll(stream);

        // Assert
        Message(results.ShouldHaveSingleItem()).ShouldBeOfType<AgentHeartbeat>();
    }

    [Test]
    public async Task ReadAll_ReturnsBothMessages_WhenTheyArriveTogether()
    {
        // Arrange
        using var stream = Text("""{"type":"hello","protocolVersion":1}""" + "\n" + Heartbeat + "\n");

        // Act
        var results = await ReadAll(stream);

        // Assert
        results.Select(Message).ShouldBe([new AgentHello(1), new AgentHeartbeat()]);
    }

    [TestCaseSource(nameof(_malformedLines))]
    public async Task ReadAll_ReturnsMalformed_WhenLineIsNoMessage(byte[] line)
    {
        // Arrange
        using var stream = new MemoryStream([.. line, (byte)'\n']);

        // Act
        var results = await ReadAll(stream);

        // Assert
        Problem(results.ShouldHaveSingleItem()).ShouldBe(MessageProblem.Malformed);
    }

    [Test]
    public async Task ReadAll_ReturnsMessage_WhenLineHasMaximumLength()
    {
        // Arrange
        using var stream = Text(Heartbeat.PadRight(MaxLineBytes) + "\n");

        // Act
        var results = await ReadAll(stream);

        // Assert
        Message(results.ShouldHaveSingleItem()).ShouldBeOfType<AgentHeartbeat>();
    }

    [TestCase("\n")]
    [TestCase("")]
    public async Task ReadAll_ReturnsTooLong_WhenLineIsOneByteLonger(string lineEnd)
    {
        // Arrange
        using var stream = Text(Heartbeat.PadRight(MaxLineBytes + 1) + lineEnd);

        // Act
        var results = await ReadAll(stream);

        // Assert
        Problem(results.ShouldHaveSingleItem()).ShouldBe(MessageProblem.TooLong);
    }

    [Test]
    public async Task ReadAll_Ends_WhenStreamEndsInsideLine()
    {
        // Arrange
        using var stream = Text(Heartbeat + "\n" + """{"type":""");

        // Act
        var results = await ReadAll(stream);

        // Assert
        Message(results.ShouldHaveSingleItem()).ShouldBeOfType<AgentHeartbeat>();
    }

    [Test]
    public async Task ReadAll_Ends_WhenStreamThrowsIoException()
    {
        // Arrange
        using var stream = Substitute.ForPartsOf<Stream>();
        stream.Configure().ReadAsync(default!, default, default, default).ThrowsAsyncForAnyArgs(new IOException());

        // Act
        var results = await ReadAll(stream);

        // Assert
        results.ShouldBeEmpty();
    }

    [Test]
    public async Task ReadAll_Ends_WhenMessageIsInvalid()
    {
        // Arrange
        using var stream = Chunks("{\n" + Heartbeat + "\n", Heartbeat + "\n");

        // Act
        var results = await ReadAll(stream);

        // Assert
        Problem(results.ShouldHaveSingleItem()).ShouldBe(MessageProblem.Malformed);
    }

    [Test]
    public async Task ReadAll_Throws_WhenCancelled()
    {
        // Arrange
        using var stream = Text(Heartbeat + "\n");
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act and Assert
        await Should.ThrowAsync<OperationCanceledException>(() => ReadAll(stream, cancellation.Token));
    }

    // A stream that returns one chunk per read, then its end.
    private static Stream Chunks(params ReadOnlySpan<string> chunks)
    {
        var waiting = new Queue<byte[]>(chunks.ToArray().Select(Encoding.UTF8.GetBytes));
        var stream = Substitute.ForPartsOf<Stream>();
        stream
            .Configure()
            .ReadAsync(default!, default, default, default)
            .ReturnsForAnyArgs(call => Next(call.Arg<byte[]>(), call.ArgAt<int>(1)));
        return stream;

        int Next(byte[] buffer, int offset)
        {
            if (!waiting.TryDequeue(out var chunk))
                return 0;

            chunk.CopyTo(buffer, offset);
            return chunk.Length;
        }
    }

    private static MemoryStream Text(string text) => new(Encoding.UTF8.GetBytes(text));

    private static async Task<List<ReadMessageResult<AgentMessage>>> ReadAll(
        Stream stream,
        CancellationToken cancellationToken = default
    )
    {
        List<ReadMessageResult<AgentMessage>> results = [];
        var messages = MessageReader.ReadAll(stream, ChannelJsonContext.Default.AgentMessage, cancellationToken);
        await foreach (var result in messages)
            results.Add(result);

        return results;
    }

    private static AgentMessage Message(ReadMessageResult<AgentMessage> result) =>
        result.Value.ShouldBeOfType<MessageReceived<AgentMessage>>().Message;

    private static MessageProblem Problem(ReadMessageResult<AgentMessage> result) =>
        result.Value.ShouldBeOfType<InvalidMessageError>().Problem;
}
