using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Hosting;

namespace Brushka.Windows.Agent.UnitTests.Hosting;

public sealed class AgentLifetimeTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);
    private readonly List<int> _shutdowns = [];

    [SetUp]
    public void SetUp() => _shutdowns.Clear();

    [Test]
    public async Task Run_EndsApplicationWithExitCode2_WhenNeverWelcomed()
    {
        // Arrange
        var lifetime = Lifetime((_, _) => Task.FromResult(LinkEnd.NeverWelcomed));

        // Act
        await lifetime.Run("pipe").WaitAsync(_limit);

        // Assert
        _shutdowns.ShouldBe([2]);
        lifetime.ExitCode.ShouldBe(2);
    }

    [Test]
    public async Task SessionEnding_CancelsConnectionAndSetsExitCode3_WhenConnectionRuns()
    {
        // Arrange
        var lifetime = Lifetime(
            async (_, cancellationToken) =>
            {
                await Task.Delay(Timeout.Infinite, cancellationToken)
                    .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                return LinkEnd.Stopped;
            }
        );
        var running = lifetime.Run("pipe");

        // Act
        lifetime.SessionEnding();

        // Assert
        await running.WaitAsync(_limit);
        lifetime.ExitCode.ShouldBe(3);
        _shutdowns.ShouldBeEmpty();
    }

    [Test]
    public async Task Run_Throws_WhenConnectionFails()
    {
        // Arrange
        var lifetime = Lifetime((_, _) => throw new InvalidOperationException("boom"));

        // Act and Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(() => lifetime.Run("pipe"));
        exception.Message.ShouldBe("boom");
        _shutdowns.ShouldBeEmpty();
    }

    private AgentLifetime Lifetime(Func<string, CancellationToken, Task<LinkEnd>> run) =>
        new(new FakeLink(run), _shutdowns.Add);

    private sealed class FakeLink : IServiceLink
    {
        private readonly Func<string, CancellationToken, Task<LinkEnd>> _run;

        public FakeLink(Func<string, CancellationToken, Task<LinkEnd>> run)
        {
            _run = run;
        }

        public Task<LinkEnd> Run(string pipeName, CancellationToken cancellationToken) =>
            _run(pipeName, cancellationToken);
    }
}
