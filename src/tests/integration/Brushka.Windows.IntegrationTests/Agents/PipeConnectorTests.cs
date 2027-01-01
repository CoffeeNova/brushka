using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Time;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.Infrastructure.Agents;
using Brushka.Windows.IntegrationTests.Support;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Windows.IntegrationTests.Agents;

public sealed class PipeConnectorTests
{
    // The rights the service grants to the user of a session.
    private const PipeAccessRights GrantedRights =
        PipeAccessRights.ReadData
        | PipeAccessRights.WriteData
        | PipeAccessRights.ReadAttributes
        | PipeAccessRights.WriteAttributes
        | PipeAccessRights.ReadPermissions
        | PipeAccessRights.Synchronize;

    private readonly PipeConnector _connector = new();

    [Test]
    public async Task Connect_ReturnsConnected_WhenPipeWaits()
    {
        // Arrange
        using var identity = WindowsIdentity.GetCurrent();
        var name = NewName();
        await using var server = Server(name, identity.User!);
        var accepting = server.WaitForConnectionAsync(Token);

        // Act
        var result = await _connector.Connect(name, Token);

        // Assert
        var connected = result.Value.ShouldBeOfType<ServiceConnected>();
        await using var stream = connected.Stream;
        await accepting;
    }

    [Test]
    public async Task Connect_ReturnsUnavailable_WhenPipeIsMissing()
    {
        // Act
        var result = await _connector.Connect(NewName(), Token);

        // Assert
        result.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    [Test]
    public async Task Connect_ReturnsUnavailable_WhenAccessIsDenied()
    {
        // Arrange
        using var identity = WindowsIdentity.GetCurrent();
        Assume.That(identity.IsSystem, Is.False, "The pipe is for SYSTEM, which may then open it.");
        var name = NewName();
        await using var server = Server(name, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null));

        // Act
        var result = await _connector.Connect(name, Token);

        // Assert
        result.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    [Test]
    public async Task Connect_ReceivesPairingStatus_WhenServiceReportsIt()
    {
        // Arrange
        var pairing = new PairingState(new LatestValueBroadcaster<PairingStatus>());
        using var channel = OpenChannel(pairing);
        await using var serving = Serve(channel);
        await using var stream = await Open(channel.PipeName);
        await using var messages = Read(stream);
        var welcome = await Greet(stream, messages);

        // Act
        pairing.Report(new PairingConnected("Smith"));

        // Assert
        var status = await Next(messages);
        welcome.ShouldBe(new ServiceWelcome(ChannelProtocol.Version));
        status.ShouldBe(new ServicePairing(new PairingConnected("Smith")));
    }

    private static IAgentChannel OpenChannel(PairingState pairing)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var factory = new AgentChannelFactory(
            new WindowsAgentPipes(),
            Substitute.For<IUnbiasedClock>(),
            pairing,
            TimeProvider.System,
            new FakeLogger<AgentChannel>()
        );
        return factory.Open(sessionId: 1, identity.User!.Value).Value.ShouldBeOfType<AgentChannelOpened>().Channel;
    }

    private static BackgroundRun Serve(IAgentChannel channel) =>
        new(token => channel.Serve(Environment.ProcessId, token), Token);

    private static IAsyncEnumerator<ReadMessageResult<ServiceMessage>> Read(Stream stream) =>
        MessageReader.ReadAll(stream, ChannelJsonContext.Default.ServiceMessage, Token).GetAsyncEnumerator(Token);

    private static async Task<ServiceMessage> Greet(
        Stream stream,
        IAsyncEnumerator<ReadMessageResult<ServiceMessage>> messages
    )
    {
        var type = ChannelJsonContext.Default.AgentMessage;
        await MessageWriter.Write(stream, new AgentHello(ChannelProtocol.Version), type, Token);
        return await Next(messages);
    }

    private static async Task<ServiceMessage> Next(IAsyncEnumerator<ReadMessageResult<ServiceMessage>> messages)
    {
        var moved = await messages.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5), Token);
        moved.ShouldBeTrue();
        return messages.Current.Value.ShouldBeOfType<MessageReceived<ServiceMessage>>().Message;
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private async Task<Stream> Open(string pipeName)
    {
        var result = await _connector.Connect(pipeName, Token);
        return result.Value.ShouldBeOfType<ServiceConnected>().Stream;
    }

    private static string NewName() => $"Brushka.Tests.{Guid.NewGuid():N}";

    private static NamedPipeServerStream Server(string name, SecurityIdentifier user)
    {
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(user, GrantedRights, AccessControlType.Allow));
        return NamedPipeServerStreamAcl.Create(
            name,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            inBufferSize: 0,
            outBufferSize: 0,
            security
        );
    }
}
