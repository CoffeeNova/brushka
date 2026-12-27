using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Hosting;
using NSubstitute.ExceptionExtensions;

namespace Brushka.Windows.Agent.UnitTests.Hosting;

public sealed class AgentLifetimeTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);
    private IServiceLink _link = null!;
    private Action<int> _shutdown = null!;
    private AgentLifetime _lifetime = null!;

    [SetUp]
    public void SetUp()
    {
        _link = Substitute.For<IServiceLink>();
        _shutdown = Substitute.For<Action<int>>();
        _lifetime = new AgentLifetime(_link, _shutdown);
    }

    [TearDown]
    public void TearDown() => _lifetime.Dispose();

    [Test]
    public async Task Run_EndsApplicationWithExitCode2_WhenNeverWelcomed()
    {
        // Arrange
        _link.Run("pipe", Arg.Any<CancellationToken>()).Returns(LinkEnd.NeverWelcomed);

        // Act
        await _lifetime.Run("pipe").WaitAsync(_limit);

        // Assert
        _shutdown.Received(1).Invoke(2);
        _lifetime.ExitCode.ShouldBe(2);
    }

    [Test]
    public async Task SessionEnding_CancelsConnectionAndSetsExitCode3_WhenConnectionRuns()
    {
        // Arrange
        _link.Run("pipe", Arg.Any<CancellationToken>()).Returns(call => UntilCancelled(call.Arg<CancellationToken>()));
        var running = _lifetime.Run("pipe");

        // Act
        _lifetime.SessionEnding();

        // Assert
        await running.WaitAsync(_limit);
        _lifetime.ExitCode.ShouldBe(3);
        _shutdown.DidNotReceiveWithAnyArgs().Invoke(default);
    }

    [Test]
    public async Task Run_Throws_WhenConnectionFails()
    {
        // Arrange
        _link.Run("pipe", Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

        // Act and Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(() => _lifetime.Run("pipe"));
        exception.Message.ShouldBe("boom");
        _shutdown.DidNotReceiveWithAnyArgs().Invoke(default);
    }

    private static async Task<LinkEnd> UntilCancelled(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return LinkEnd.Stopped;
    }
}
