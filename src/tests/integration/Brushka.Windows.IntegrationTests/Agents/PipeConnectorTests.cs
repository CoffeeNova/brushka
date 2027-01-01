using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Time;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.Infrastructure.Agents;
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
        using var identity = WindowsIdentity.GetCurrent();
        var pairing = new PairingState();
        using var channel = OpenChannel(pairing, identity.User!.Value);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var serving = channel.Serve(Environment.ProcessId, stop.Token);
        var result = await _connector.Connect(channel.PipeName, Token);
        await using var stream = result.Value.ShouldBeOfType<ServiceConnected>().Stream;
        var types = ChannelJsonContext.Default;
        await MessageWriter.Write(stream, new AgentHello(ChannelProtocol.Version), types.AgentMessage, Token);
        await using var messages = MessageReader.ReadAll(stream, types.ServiceMessage, Token).GetAsyncEnumerator(Token);
        var welcome = await Next(messages);

        // Act
        pairing.Report(new PairingConnected("Smith"));

        // Assert
        var status = await Next(messages);
        welcome.ShouldBe(new ServiceWelcome(ChannelProtocol.Version));
        status.ShouldBe(new ServicePairing(new PairingConnected("Smith")));
        await stop.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => serving);
    }

    private static IAgentChannel OpenChannel(PairingState pairing, string userSid)
    {
        var factory = new AgentChannelFactory(
            new WindowsAgentPipes(),
            Substitute.For<IUnbiasedClock>(),
            pairing,
            TimeProvider.System,
            new FakeLogger<AgentChannel>()
        );
        return factory.Open(sessionId: 1, userSid).Value.ShouldBeOfType<AgentChannelOpened>().Channel;
    }

    private static async Task<ServiceMessage> Next(IAsyncEnumerator<ReadMessageResult<ServiceMessage>> messages)
    {
        var moved = await messages.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5), Token);
        moved.ShouldBeTrue();
        return messages.Current.Value.ShouldBeOfType<MessageReceived<ServiceMessage>>().Message;
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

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
