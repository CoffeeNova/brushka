using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Brushka.Windows.Agent.Connection;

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
