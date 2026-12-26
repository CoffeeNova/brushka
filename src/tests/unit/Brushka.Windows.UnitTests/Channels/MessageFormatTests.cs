using System.Text;
using System.Text.Json.Serialization.Metadata;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.UnitTests.Channels;

public sealed class MessageFormatTests
{
    private static readonly TestCaseData[] _agentMessages =
    [
        new(new AgentHello(1), """{"type":"hello","protocolVersion":1}"""),
        new(new AgentHeartbeat(), """{"type":"heartbeat"}"""),
    ];

    private static readonly TestCaseData[] _serviceMessages =
    [
        new(new ServiceWelcome(1), """{"type":"welcome","protocolVersion":1}"""),
        new(new ServiceTimeLeft(80), """{"type":"timeLeft","minutes":80}"""),
        new(new ServiceTimeLeft(null), """{"type":"timeLeft","minutes":null}"""),
    ];

    [TestCaseSource(nameof(_agentMessages))]
    public async Task Write_SendsExactLine_WhenMessageIsFromAgent(AgentMessage message, string line)
    {
        // Arrange
        using var stream = new MemoryStream();

        // Act
        await MessageWriter.Write(stream, message, ChannelJsonContext.Default.AgentMessage, CancellationToken.None);

        // Assert
        Encoding.UTF8.GetString(stream.ToArray()).ShouldBe(line + "\n");
    }

    [TestCaseSource(nameof(_serviceMessages))]
    public async Task Write_SendsExactLine_WhenMessageIsFromService(ServiceMessage message, string line)
    {
        // Arrange
        using var stream = new MemoryStream();

        // Act
        await MessageWriter.Write(stream, message, ChannelJsonContext.Default.ServiceMessage, CancellationToken.None);

        // Assert
        Encoding.UTF8.GetString(stream.ToArray()).ShouldBe(line + "\n");
    }

    [TestCaseSource(nameof(_agentMessages))]
    public async Task ReadAll_ReturnsMessage_WhenLineIsFromAgent(AgentMessage message, string line)
    {
        // Act
        var received = await ReadOne(line, ChannelJsonContext.Default.AgentMessage);

        // Assert
        received.ShouldBe(message);
    }

    [TestCaseSource(nameof(_serviceMessages))]
    public async Task ReadAll_ReturnsMessage_WhenLineIsFromService(ServiceMessage message, string line)
    {
        // Act
        var received = await ReadOne(line, ChannelJsonContext.Default.ServiceMessage);

        // Assert
        received.ShouldBe(message);
    }

    private static async Task<T> ReadOne<T>(string line, JsonTypeInfo<T> type)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(line + "\n"));
        List<ReadMessageResult<T>> results = [];
        await foreach (var result in MessageReader.ReadAll(stream, type, CancellationToken.None))
            results.Add(result);

        return results.ShouldHaveSingleItem().Value.ShouldBeOfType<MessageReceived<T>>().Message;
    }
}
