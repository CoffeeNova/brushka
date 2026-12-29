using Brushka.Windows.Application.Server;
using Brushka.Windows.Service.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Windows.IntegrationTests.Hosting;

public class ServerReachabilityCheckTests
{
    [Test]
    public async Task ExecuteAsync_LogsInformation_WhenServerIsReachable()
    {
        // Arrange
        var result = new ServerReachable(200, TimeSpan.FromMilliseconds(12));

        // Act
        var records = await RecordsOfCheck(result);

        // Assert
        var record = records.ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.StructuredState!.ShouldContain(pair => pair.Key == "StatusCode" && pair.Value == "200");
    }

    [Test]
    public async Task ExecuteAsync_LogsWarning_WhenServerIsUnreachable()
    {
        // Arrange
        var result = new ServerUnreachableError(ServerUnreachableReason.ConnectionFailed, null);

        // Act
        var records = await RecordsOfCheck(result);

        // Assert
        var record = records.ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Exception.ShouldBeNull();
        record.StructuredState!.ShouldContain(pair => pair.Key == "Reason" && pair.Value == "ConnectionFailed");
    }

    [Test]
    public async Task ExecuteAsync_LogsStatusAsNumber_WhenServerAnswersWithUnexpectedStatus()
    {
        // Arrange
        var result = new ServerUnreachableError(ServerUnreachableReason.UnexpectedStatus, 503);

        // Act
        var records = await RecordsOfCheck(result);

        // Assert
        var record = records.ShouldHaveSingleItem();
        record.StructuredState!.ShouldContain(pair => pair.Key == "StatusCode" && pair.Value == "503");
    }

    [Test]
    public async Task ExecuteAsync_LogsNothing_WhenStoppedDuringCheck()
    {
        // Arrange
        var reachability = Substitute.For<IServerReachability>();
        reachability
            .Check(Arg.Any<CancellationToken>())
            .Returns(call => WaitUntilCanceled(call.Arg<CancellationToken>()));
        var logger = new FakeLogger<ServerReachabilityCheck>();
        using var sut = new ServerReachabilityCheck(reachability, logger);
        await sut.StartAsync(Token);

        // Act
        await sut.StopAsync(Token);

        // Assert
        logger.Collector.GetSnapshot().ShouldBeEmpty();
        sut.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
    }

    private static async Task<IReadOnlyList<FakeLogRecord>> RecordsOfCheck(ServerReachabilityResult result)
    {
        var reachability = Substitute.For<IServerReachability>();
        reachability.Check(Arg.Any<CancellationToken>()).Returns(result);
        var logger = new FakeLogger<ServerReachabilityCheck>();
        using var sut = new ServerReachabilityCheck(reachability, logger);
        await RunToCompletion(sut, Token);
        return logger.Collector.GetSnapshot();
    }

    private static async Task<ServerReachabilityResult> WaitUntilCanceled(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return new ServerReachable(200, TimeSpan.Zero);
    }

    private static async Task RunToCompletion(ServerReachabilityCheck sut, CancellationToken cancellationToken)
    {
        await sut.StartAsync(cancellationToken);
        await sut.ExecuteTask!;
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;
}
