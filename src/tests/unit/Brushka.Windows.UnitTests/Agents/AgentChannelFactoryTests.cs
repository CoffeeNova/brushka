using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Overlay;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Time;
using Brushka.Windows.Contracts.Pairing;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Windows.UnitTests.Agents;

public sealed class AgentChannelFactoryTests
{
    private const string Sid = "S-1-5-21-1-2-3-1001";

    private IAgentPipes _pipes = null!;
    private IOverlayOrders _overlays = null!;
    private AgentChannelFactory _factory = null!;

    [SetUp]
    public void SetUp()
    {
        _pipes = Substitute.For<IAgentPipes>();
        _pipes.Create(default!, default!).ReturnsForAnyArgs(_ => new AgentPipeCreated(Substitute.For<IAgentPipe>()));
        _pipes
            .CreateForCurrentUser(default!)
            .ReturnsForAnyArgs(_ => new AgentPipeCreated(Substitute.For<IAgentPipe>()));
        _overlays = Substitute.For<IOverlayOrders>();
        _factory = new AgentChannelFactory(
            _pipes,
            Substitute.For<IUnbiasedClock>(),
            new PairingState(new LatestValueBroadcaster<PairingStatus>()),
            _overlays,
            TimeProvider.System,
            new FakeLogger<AgentChannel>()
        );
    }

    [Test]
    public void Open_CreatesPipeWithRandomName_WhenCalledTwice()
    {
        // Act
        var first = Opened(_factory.Open(1, Sid));
        var second = Opened(_factory.Open(1, Sid));

        // Assert
        first.PipeName.ShouldMatch(@"^Brushka\.Agent\.[0-9a-f]{32}$");
        second.PipeName.ShouldNotBe(first.PipeName);
        _pipes.Received(1).Create(first.PipeName, Sid);
    }

    [Test]
    public void OpenForDevelopment_UsesFixedName_WhenCalled()
    {
        // Act
        var channel = Opened(_factory.OpenForDevelopment());

        // Assert
        channel.PipeName.ShouldBe("brushka-dev");
        _pipes.Received(1).CreateForCurrentUser("brushka-dev");
    }

    [Test]
    public void Open_UsesOverlayOfSignIn_WhenCalled()
    {
        // Act
        Opened(_factory.Open(1, Sid));

        // Assert
        _overlays.Received(1).OfSignIn(1, Sid);
        _overlays.DidNotReceive().ForDevelopment();
    }

    [Test]
    public void OpenForDevelopment_UsesDevelopmentOverlay_WhenCalled()
    {
        // Act
        Opened(_factory.OpenForDevelopment());

        // Assert
        _overlays.Received(1).ForDevelopment();
        _overlays.DidNotReceiveWithAnyArgs().OfSignIn(default, default!);
    }

    [Test]
    public void Open_ReturnsError_WhenPipeCannotBeCreated()
    {
        // Arrange
        _pipes.Create(default!, default!).ReturnsForAnyArgs(new PipeCreationFailedError(5));

        // Act
        var result = _factory.Open(1, Sid);

        // Assert
        result.Value.ShouldBe(new PipeCreationFailedError(5));
    }

    private static IAgentChannel Opened(OpenChannelResult result) =>
        result.Value.ShouldBeOfType<AgentChannelOpened>().Channel;
}
