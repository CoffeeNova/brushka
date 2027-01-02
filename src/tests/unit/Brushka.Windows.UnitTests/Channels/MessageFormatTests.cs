using System.Text;
using System.Text.Json.Serialization.Metadata;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.UnitTests.Channels;

public sealed class MessageFormatTests
{
    private static readonly TestCaseData[] _agentMessages =
    [
        new(new AgentHello(1), """{"type":"hello","protocolVersion":1}"""),
        new(new AgentHeartbeat(), """{"type":"heartbeat"}"""),
        new(new AgentStartPairing(), """{"type":"startPairing"}"""),
        new(new AgentOverlayShown(), """{"type":"overlayShown"}"""),
    ];

    private static readonly TestCaseData[] _serviceMessages =
    [
        new(new ServiceWelcome(1), """{"type":"welcome","protocolVersion":1}"""),
        new(new ServiceTimeLeft(80), """{"type":"timeLeft","minutes":80}"""),
        new(new ServiceTimeLeft(null), """{"type":"timeLeft","minutes":null}"""),
        new(new ServiceOverlay(true), """{"type":"overlay","isShown":true}"""),
        new(new ServicePairing(new PairingPreparing()), """{"type":"pairing","status":{"state":"preparing"}}"""),
        new(
            new ServicePairing(new PairingCode("BCDF-GHJK", "https://panel.example/devices/add?code=BCDF-GHJK")),
            """{"type":"pairing","status":{"state":"code","userCode":"BCDF-GHJK","link":"https://panel.example/devices/add?code=BCDF-GHJK"}}"""
        ),
        new(new ServicePairing(new PairingUnavailable()), """{"type":"pairing","status":{"state":"unavailable"}}"""),
        new(new ServicePairing(new PairingStopped()), """{"type":"pairing","status":{"state":"stopped"}}"""),
        new(
            new ServicePairing(new PairingConnected(null)),
            """{"type":"pairing","status":{"state":"connected","familyName":null}}"""
        ),
        new(
            new ServicePairing(new PairingConnected("Smith")),
            """{"type":"pairing","status":{"state":"connected","familyName":"Smith"}}"""
        ),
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

    [Test]
    public void ToString_ContainsNoCodeOrFamily_WhenStatusHasThem()
    {
        // Act
        var code = new ServicePairing(new PairingCode("BCDF-GHJK", "https://panel.example/x")).ToString();
        var connected = new ServicePairing(new PairingConnected("Smith")).ToString();

        // Assert
        code.ShouldNotContain("BCDF-GHJK");
        code.ShouldNotContain("panel.example");
        connected.ShouldNotContain("Smith");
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
