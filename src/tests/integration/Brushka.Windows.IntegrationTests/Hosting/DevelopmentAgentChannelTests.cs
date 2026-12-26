using Brushka.Windows.Application.Agents;
using Brushka.Windows.Service.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Windows.IntegrationTests.Hosting;

public sealed class DevelopmentAgentChannelTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);
    private IAgentChannelFactory _channels = null!;
    private FakeLogger<DevelopmentAgentChannel> _logger = null!;
    private DevelopmentAgentChannel _service = null!;

    [SetUp]
    public void SetUp()
    {
        _channels = Substitute.For<IAgentChannelFactory>();
        _logger = new FakeLogger<DevelopmentAgentChannel>();
        _service = new DevelopmentAgentChannel(_channels, _logger);
    }

    [TearDown]
    public void TearDown() => _service.Dispose();

    [Test]
    public async Task StopAsync_EndsChannel_WhenServiceStops()
    {
        // Arrange
        var channel = Substitute.For<IAgentChannel>();
        var serving = new TaskCompletionSource();
        channel
            .Serve(null, Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                serving.SetResult();
                return Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            });
        _channels.OpenForDevelopment().Returns(new AgentChannelOpened(channel));
        await _service.StartAsync(Token);
        await serving.Task.WaitAsync(_limit, Token);

        // Act
        await _service.StopAsync(Token);

        // Assert
        _service.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
        channel.Received(1).Dispose();
    }

    [Test]
    public async Task ExecuteAsync_Warns_WhenPipeCannotBeCreated()
    {
        // Arrange
        _channels.OpenForDevelopment().Returns(new PipeCreationFailedError(231));

        // Act
        await _service.StartAsync(Token);
        await _service.ExecuteTask!.WaitAsync(_limit, Token);

        // Assert
        var warning = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        warning.Level.ShouldBe(LogLevel.Warning);
        warning.GetStructuredStateValue("Win32Error").ShouldBe("231");
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;
}
