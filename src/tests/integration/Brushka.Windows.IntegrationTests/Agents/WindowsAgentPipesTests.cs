using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Infrastructure.Agents;
using Brushka.Windows.IntegrationTests.Support;

namespace Brushka.Windows.IntegrationTests.Agents;

public sealed class WindowsAgentPipesTests
{
    private const PipeAccessRights ClientRights =
        PipeAccessRights.ReadData
        | PipeAccessRights.WriteData
        | PipeAccessRights.ReadAttributes
        | PipeAccessRights.WriteAttributes
        | PipeAccessRights.ReadPermissions
        | PipeAccessRights.Synchronize;

    private const int ConnectMilliseconds = 2000;

    private readonly WindowsAgentPipes _pipes = new();

    [Test]
    public async Task CreateForCurrentUser_SetsThreeRules_WhenNameIsFree()
    {
        // Arrange
        using var identity = WindowsIdentity.GetCurrent();
        Assume.That(identity.IsSystem, Is.False, "SYSTEM already has a rule of its own.");
        var name = NewName();

        // Act
        using var pipe = Created(_pipes.CreateForCurrentUser(name));

        // Assert
        using var client = Client(name);
        await client.ConnectAsync(ConnectMilliseconds, Token);
        var security = client.GetAccessControl();
        security.AreAccessRulesProtected.ShouldBeTrue();
        Rules(security)
            .ShouldBe(
                [
                    Rule(WellKnownSidType.NetworkSid, PipeAccessRights.FullControl, AccessControlType.Deny),
                    Rule(WellKnownSidType.LocalSystemSid, PipeAccessRights.FullControl, AccessControlType.Allow),
                    (identity.User!.Value, ClientRights, AccessControlType.Allow),
                ],
                ignoreOrder: true
            );
    }

    [Test]
    public async Task Accept_ReturnsConnectionOfThisProcess_WhenClientConnects()
    {
        // Arrange
        var name = NewName();
        using var pipe = Created(_pipes.CreateForCurrentUser(name));
        var accepting = pipe.Accept(Token);
        using var client = Client(name);

        // Act
        await client.ConnectAsync(ConnectMilliseconds, Token);
        var connection = await accepting;

        // Assert
        connection.ProcessId.ShouldBe(Environment.ProcessId);
        var received = await Transfer(client, connection.Stream, 7);
        received.ShouldBe(7);
        var answered = await Transfer(connection.Stream, client, 8);
        answered.ShouldBe(8);
    }

    [Test]
    public async Task Accept_ReturnsConnection_WhenClientConnectedBefore()
    {
        // Arrange
        var name = NewName();
        using var pipe = Created(_pipes.CreateForCurrentUser(name));
        using var client = Client(name);
        await client.ConnectAsync(ConnectMilliseconds, Token);

        // Act
        var connection = await pipe.Accept(Token);

        // Assert
        connection.ProcessId.ShouldBe(Environment.ProcessId);
    }

    [Test]
    public async Task Accept_ReturnsNextClient_WhenFirstLeftBeforeIt()
    {
        // Arrange
        var name = NewName();
        using var pipe = Created(_pipes.CreateForCurrentUser(name));
        using (var leaving = Client(name))
            await leaving.ConnectAsync(ConnectMilliseconds, Token);

        // Act
        var accepting = pipe.Accept(Token);
        using var client = Client(name);
        await client.ConnectAsync(ConnectMilliseconds, Token);

        // Assert
        var connection = await accepting;
        connection.ProcessId.ShouldBe(Environment.ProcessId);
    }

    [Test]
    public async Task Accept_WorksAgain_WhenClientLeftWhileConnected()
    {
        // Arrange
        var name = NewName();
        using var pipe = Created(_pipes.CreateForCurrentUser(name));
        AgentConnection connection;
        using (var first = Client(name))
        {
            await first.ConnectAsync(ConnectMilliseconds, Token);
            connection = await pipe.Accept(Token);
        }

        var read = await connection.Stream.ReadAsync(new byte[1], Token);
        read.ShouldBe(0);
        pipe.Disconnect();

        // Act
        var accepting = pipe.Accept(Token);
        using var second = Client(name);
        await second.ConnectAsync(ConnectMilliseconds, Token);

        // Assert
        var next = await accepting;
        next.ProcessId.ShouldBe(Environment.ProcessId);
    }

    [Test]
    public async Task Accept_WorksAgain_WhenPipeWasDisconnected()
    {
        // Arrange
        var name = NewName();
        using var pipe = Created(_pipes.CreateForCurrentUser(name));
        using var first = Client(name);
        await first.ConnectAsync(ConnectMilliseconds, Token);
        await pipe.Accept(Token);
        pipe.Disconnect();

        // Act
        var accepting = pipe.Accept(Token);
        using var second = Client(name);
        await second.ConnectAsync(ConnectMilliseconds, Token);

        // Assert
        var connection = await accepting;
        connection.ProcessId.ShouldBe(Environment.ProcessId);
    }

    [Test]
    public async Task Accept_Throws_WhenCancelled()
    {
        // Arrange
        using var pipe = Created(_pipes.CreateForCurrentUser(NewName()));
        using var cancellation = new CancellationTokenSource();
        var accepting = pipe.Accept(cancellation.Token);

        // Act and Assert
        await cancellation.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => accepting);
    }

    [Test]
    public async Task Create_RefusesCurrentUser_WhenPipeIsForAnotherUser()
    {
        // Arrange
        using var identity = WindowsIdentity.GetCurrent();
        Assume.That(identity.IsSystem, Is.False, "SYSTEM may open every agent pipe.");
        var name = NewName();
        using var pipe = Created(_pipes.Create(name, TestSids.SidA));
        using var client = Client(name);

        // Act and Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(() => client.ConnectAsync(ConnectMilliseconds, Token));
    }

    [Test]
    public async Task Create_RefusesSecondClient_WhenOneIsConnected()
    {
        // Arrange
        var name = NewName();
        using var pipe = Created(_pipes.CreateForCurrentUser(name));
        using var first = Client(name);
        await first.ConnectAsync(ConnectMilliseconds, Token);
        using var second = Client(name);

        // Act and Assert
        await Should.ThrowAsync<TimeoutException>(() => second.ConnectAsync(500, Token));
    }

    [Test]
    public void Create_ReturnsError_WhenNameIsTaken()
    {
        // Arrange
        var name = NewName();
        using var first = Created(_pipes.CreateForCurrentUser(name));

        // Act
        var result = _pipes.CreateForCurrentUser(name);

        // Assert
        result.Value.ShouldBeOfType<PipeCreationFailedError>().Win32Error.ShouldBeGreaterThan(0);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static string NewName() => $"Brushka.Tests.{Guid.NewGuid():N}";

    private static IAgentPipe Created(CreatePipeResult result) => result.Value.ShouldBeOfType<AgentPipeCreated>().Pipe;

    private static NamedPipeClientStream Client(string name) =>
        new(
            ".",
            name,
            ClientRights,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Anonymous,
            HandleInheritability.None
        );

    private static async Task<int> Transfer(Stream from, Stream to, byte value)
    {
        await from.WriteAsync(new[] { value }, Token);
        var buffer = new byte[1];
        await to.ReadExactlyAsync(buffer, Token);
        return buffer[0];
    }

    private static List<(string, PipeAccessRights, AccessControlType)> Rules(PipeSecurity security) =>
        [
            .. security
                .GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
                .Cast<PipeAccessRule>()
                .Select(rule => (rule.IdentityReference.Value, rule.PipeAccessRights, rule.AccessControlType)),
        ];

    private static (string, PipeAccessRights, AccessControlType) Rule(
        WellKnownSidType sid,
        PipeAccessRights rights,
        AccessControlType type
    ) => (new SecurityIdentifier(sid, domainSid: null).Value, rights, type);
}
