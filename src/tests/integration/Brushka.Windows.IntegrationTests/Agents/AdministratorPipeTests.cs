using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Reset;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.Infrastructure.Agents;
using Brushka.Windows.IntegrationTests.Support;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Windows.IntegrationTests.Agents;

// Not parallel: the service host opens the same pipe in other fixtures.
[NonParallelizable]
public sealed class AdministratorPipeTests
{
    private const string AccessDenied = nameof(UnauthorizedAccessException);
    private const int ConnectMilliseconds = 2000;

    private readonly WindowsAgentPipes _pipes = new();

    [Test]
    [Category("Elevated")]
    public async Task CreateForAdministrators_Succeeds_WhenProcessIsElevated()
    {
        // Arrange
        Elevation.Require();

        // Act
        using var pipe = Created(_pipes.CreateForAdministrators(ResetProtocol.PipeName));

        // Assert
        await using var client = Client(ResetProtocol.PipeName);
        await client.ConnectAsync(ConnectMilliseconds, Token);
        client.IsConnected.ShouldBeTrue();
    }

    // Otherwise a child could take the name while the service is stopped.
    [Test]
    [Category("Elevated")]
    public async Task CreateForAdministrators_RefusesCreation_WhenUserIsBasic()
    {
        // Arrange
        Elevation.Require();
        var ordinary = await BasicUser.RunPowerShell(CreatePipe($"Brushka.Tests.{Guid.NewGuid():N}"), Token);

        // Act
        var result = await BasicUser.RunPowerShell(CreatePipe(ResetProtocol.PipeName), Token);

        // Assert
        ordinary.ShouldBe("ok");
        result.ShouldBe(AccessDenied);
    }

    [Test]
    [Category("Elevated")]
    public async Task CreateForAdministrators_RefusesConnection_WhenUserIsBasic()
    {
        // Arrange
        Elevation.Require();
        using var pipe = Created(_pipes.CreateForAdministrators(ResetProtocol.PipeName));
        var script = $"""
            $rights = [IO.Pipes.PipeAccessRights]{(int)ChannelProtocol.ClientRights}
            $client = New-Object IO.Pipes.NamedPipeClientStream('.', '{ResetProtocol.PipeName}', $rights, 'None', 'Anonymous', 'None')
            $client.Connect({ConnectMilliseconds})
            """;

        // Act
        var result = await BasicUser.RunPowerShell(script, Token);

        // Assert
        result.ShouldBe(AccessDenied);
    }

    [Test]
    [Category("Elevated")]
    public async Task Reset_ReturnsConfirmed_WhenListenerRuns()
    {
        // Arrange
        Elevation.Require();
        var reset = Substitute.For<IPairingReset>();
        reset.Reset(default).ReturnsForAnyArgs(new PairingWasReset());
        await using var listening = Listen(reset);

        // Otherwise an installed service holds the pipe, and the request would reset this PC.
        listening.Running.IsCompleted.ShouldBeFalse();

        // Act
        var result = await new ResetClient(new PipeConnector(), TimeProvider.System).Reset(Token);

        // Assert
        result.Value.ShouldBeOfType<ResetConfirmed>();
        await reset.ReceivedWithAnyArgs(1).Reset(default);
    }

    [Test]
    public void CreateForAdministrators_SetsThreeRules_WhenNameIsFree()
    {
        // Arrange
        var name = $"Brushka.Tests.{Guid.NewGuid():N}";

        // Act
        using var pipe = Created(_pipes.CreateForAdministrators(name));

        // Assert
        // Read through the file API: without elevation this process may read the rules but not connect.
        var security = new FileSecurity($@"\\.\pipe\{name}", AccessControlSections.Access);
        security.AreAccessRulesProtected.ShouldBeTrue();
        Rules(security).ShouldBe(ExpectedRules(), ignoreOrder: true);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private BackgroundRun Listen(IPairingReset reset)
    {
        var listener = new ResetListener(_pipes, reset, TimeProvider.System, new FakeLogger<ResetListener>());
        return new BackgroundRun(listener.Run, Token);
    }

    private static string CreatePipe(string name) =>
        $"$pipe = New-Object IO.Pipes.NamedPipeServerStream('{name}'); $pipe.Dispose()";

    private static IEnumerable<(string, int, AccessControlType)> Rules(FileSecurity security) =>
        security
            .GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Select(rule => (rule.IdentityReference.Value, (int)rule.FileSystemRights, rule.AccessControlType));

    private static (string, int, AccessControlType)[] ExpectedRules() =>
        [
            Rule(WellKnownSidType.NetworkSid, PipeAccessRights.FullControl, AccessControlType.Deny),
            Rule(WellKnownSidType.LocalSystemSid, PipeAccessRights.FullControl, AccessControlType.Allow),
            Rule(WellKnownSidType.BuiltinAdministratorsSid, ChannelProtocol.ClientRights, AccessControlType.Allow),
        ];

    private static IAgentPipe Created(CreatePipeResult result) => result.Value.ShouldBeOfType<AgentPipeCreated>().Pipe;

    private static NamedPipeClientStream Client(string name) =>
        new(
            ".",
            name,
            ChannelProtocol.ClientRights,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Anonymous,
            HandleInheritability.None
        );

    private static (string, int, AccessControlType) Rule(
        WellKnownSidType sid,
        PipeAccessRights rights,
        AccessControlType type
    ) => (new SecurityIdentifier(sid, domainSid: null).Value, (int)rights, type);
}
